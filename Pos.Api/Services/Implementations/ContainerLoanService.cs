using Microsoft.EntityFrameworkCore;
using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.ContainerLoans;
using Pos.Api.DTOs.ContainerReturns;
using Pos.Api.Models;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Services.Implementations;

public class ContainerLoanService(AppDbContext db, ISettlementGuard guard) : IContainerLoanService
{
    public async Task<IEnumerable<ContainerLoanResponse>> GetAllAsync(Guid? customerId)
    {
        var q = db.ContainerLoans
            .Include(cl => cl.Customer)
            .Include(cl => cl.Product)
            .Include(cl => cl.Creator)
            .Where(cl => !cl.IsReversed)
            .AsQueryable();

        if (customerId.HasValue)
            q = q.Where(cl => cl.CustomerId == customerId.Value);

        return await q
            .OrderByDescending(cl => cl.CreatedAt)
            .Select(cl => new ContainerLoanResponse(
                cl.Id, cl.TransactionId, cl.CustomerId, cl.Customer.Name,
                cl.ProductId, cl.Product.Name, cl.Product.Unit,
                cl.Quantity, cl.Note, cl.Creator.Name, cl.CreatedAt))
            .ToListAsync();
    }

    [Obsolete("Use CreateBulkAsync instead for better performance and stock movement recording")]
    public async Task<(ContainerLoanResponse? Loan, string? Error)> CreateAsync(
        CreateContainerLoanRequest request, Guid createdBy)
    {
        var product = await db.Products.FindAsync(request.ProductId);
        if (product is null || product.Category != ProductCategory.Refillable)
            return (null, "Hanya produk refillable yang bisa dipinjamkan.");

        var customer = await db.Customers.FindAsync(request.CustomerId);
        if (customer is null || !customer.IsActive)
            return (null, "Pelanggan tidak valid.");

        if (request.Quantity == 0)
            return (null, "Jumlah wajib diisi dan tidak boleh nol.");

        if (await EnsureDayOpenAsync(createdBy) is { } dayError) return (null, dayError);

        var loan = new ContainerLoan
        {
            CustomerId = request.CustomerId,
            ProductId = request.ProductId,
            Quantity = request.Quantity,
            Note = request.Notes,
            CreatedBy = createdBy
        };
        db.ContainerLoans.Add(loan);
        await db.SaveChangesAsync();

        var creator = await db.Users.FindAsync(createdBy);
        return (new ContainerLoanResponse(
            loan.Id, null, customer.Id, customer.Name,
            product.Id, product.Name, product.Unit,
            loan.Quantity, loan.Note, creator!.Name, loan.CreatedAt), null);
    }

    public async Task<(IEnumerable<ContainerLoanResponse>? Loans, string? Error)> CreateBulkAsync(
        BulkCreateContainerLoanRequest request, Guid createdBy)
    {
        var customer = await db.Customers.FindAsync(request.CustomerId);
        if (customer is null || !customer.IsActive)
            return (null, "Pelanggan tidak valid.");

        var location = await db.Locations.FindAsync(request.LocationId);
        if (location is null || !location.IsActive)
            return (null, "Lokasi tidak valid.");

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var prod) || prod.Category != ProductCategory.Refillable)
                return (null, $"Produk {item.ProductId} tidak ditemukan atau bukan produk refillable.");
            if (item.Quantity == 0)
                return (null, "Jumlah tidak boleh nol.");
            if (!Enum.TryParse<ContainerStatus>(item.ContainerStatus, ignoreCase: true, out var cs) || cs == ContainerStatus.Na)
                return (null, $"Status kontainer tidak valid untuk produk {item.ProductId}. Pilih 'filled' atau 'empty'.");
        }

        if (await EnsureDayOpenAsync(createdBy) is { } dayError) return (null, dayError);

        var creator = await db.Users.FindAsync(createdBy);
        var loans = new List<ContainerLoan>();
        var batchId = Guid.NewGuid();

        foreach (var item in request.Items)
        {
            var prod = products[item.ProductId];
            var loanId = Guid.NewGuid();
            var loan = new ContainerLoan
            {
                Id = loanId,
                CustomerId = request.CustomerId,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                Note = item.Note ?? request.Note,
                CreatedBy = createdBy
            };
            db.ContainerLoans.Add(loan);
            loans.Add(loan);

            Enum.TryParse<ContainerStatus>(item.ContainerStatus, ignoreCase: true, out var containerStatus);
            var isLending = item.Quantity > 0; // positive = lending to customer = containers leave location
            db.StockMovements.Add(new StockMovement
            {
                ProductId = item.ProductId,
                MovementType = MovementType.Adjustment,
                ContainerStatus = containerStatus,
                Quantity = Math.Abs(item.Quantity),
                FromLocationId = isLending ? request.LocationId : null,
                ToLocationId = isLending ? null : request.LocationId,
                Note = item.Note ?? request.Note ?? "Kontainer manual",
                CreatedBy = createdBy,
                BatchId = batchId,
                ContainerLoanId = loanId
            });
        }

        await db.SaveChangesAsync();

        var responses = loans.Select(l =>
        {
            var prod = products[l.ProductId];
            return new ContainerLoanResponse(
                l.Id, null, customer.Id, customer.Name,
                prod.Id, prod.Name, prod.Unit,
                l.Quantity, l.Note, creator!.Name, l.CreatedAt);
        });

        return (responses, null);
    }

    public async Task<(ContainerReturnResponse? Return, string? Error)> CreateReturnAsync(
        CreateContainerReturnRequest request, Guid userId, string role)
    {
        var items = request.Items?.ToList() ?? [];
        if (items.Count == 0)
            return (null, "Tambahkan minimal satu kontainer kosong.");
        if (items.Any(i => i.Quantity < 1))
            return (null, "Jumlah kontainer minimal 1.");
        if (items.Select(i => i.ProductId).Distinct().Count() != items.Count)
            return (null, "Produk tidak boleh duplikat.");

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note is { Length: > 255 })
            return (null, "Catatan tidak boleh lebih dari 255 karakter.");

        // Kasir/kurir never see confidential customers (FR-CST-008), so they cannot record against one.
        var customer = await db.Customers.FindAsync(request.CustomerId);
        if (customer is null || !customer.IsActive || (role != "owner" && customer.IsConfidential))
            return (null, "Pelanggan tidak valid.");

        var location = await db.Locations.FindAsync(request.LocationId);
        if (location is null || !location.IsActive)
            return (null, "Lokasi tidak valid.");

        // Same locks as the transaction overlay: kurir → own vehicle, kasir → warehouse, owner → any.
        var locationAllowed = role switch
        {
            "owner" => true,
            "kurir" => location.Type == LocationType.Vehicle && location.AssignedTo == userId,
            "kasir" => location.Type == LocationType.Warehouse,
            _ => false
        };
        if (!locationAllowed)
            return (null, "Lokasi tidak valid untuk peran Anda.");

        var productIds = items.Select(i => i.ProductId).ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);
        if (items.Any(i => !products.TryGetValue(i.ProductId, out var p)
                           || !p.IsActive || p.Category != ProductCategory.Refillable))
            return (null, "Kontainer kosong hanya berlaku untuk produk refillable yang aktif.");

        if (await EnsureDayOpenAsync(userId) is { } dayError) return (null, dayError);

        var batchId = Guid.NewGuid();
        await using var dbTx = await db.Database.BeginTransactionAsync();
        try
        {
            foreach (var item in items)
            {
                var loanId = Guid.NewGuid();
                db.ContainerLoans.Add(new ContainerLoan
                {
                    Id = loanId,
                    CustomerId = customer.Id,
                    ProductId = item.ProductId,
                    Quantity = -item.Quantity,
                    Note = note,
                    CreatedBy = userId
                });
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.Receive,
                    ContainerStatus = ContainerStatus.Empty,
                    Quantity = item.Quantity,
                    ToLocationId = location.Id,
                    Note = note ?? "Pengembalian/Peminjaman kontainer kosong",
                    ContainerLoanId = loanId,
                    BatchId = batchId,
                    CreatedBy = userId
                });
            }

            await db.SaveChangesAsync();
            await dbTx.CommitAsync();
        }
        catch
        {
            await dbTx.RollbackAsync();
            throw;
        }

        var created = await StandaloneReturnMovements()
            .Where(m => m.BatchId == batchId)
            .ToListAsync();
        return (MapReturns(created).Single(), null);
    }

    public async Task<IEnumerable<ContainerReturnResponse>> GetReturnsAsync(Guid userId, string role, DateOnly? date)
    {
        var (start, end) = WibTimeZone.GetUtcDayBounds(date ?? WibTimeZone.TodayWib());

        var q = StandaloneReturnMovements().Where(m => m.CreatedAt >= start && m.CreatedAt < end);
        if (role is "kurir" or "kasir")
            q = q.Where(m => m.CreatedBy == userId);

        return MapReturns(await q.ToListAsync());
    }

    /// <summary>
    /// The original movements of returns without a sale: <c>receive</c> + <c>empty</c>, linked to a container
    /// loan and to no transaction. Owner manual loans (FR-CON-006) are <c>adjustment</c>, so they never match.
    /// </summary>
    private IQueryable<StockMovement> StandaloneReturnMovements() =>
        db.StockMovements
            .Include(m => m.Product)
            .Include(m => m.ToLocation)
            .Include(m => m.Creator)
            .Include(m => m.ContainerLoan!).ThenInclude(cl => cl.Customer)
            .Where(m => m.MovementType == MovementType.Receive
                        && m.ContainerStatus == ContainerStatus.Empty
                        && m.ContainerLoanId != null
                        && m.TransactionId == null
                        && !m.IsReversal);

    private static List<ContainerReturnResponse> MapReturns(IEnumerable<StockMovement> movements) =>
        movements
            .GroupBy(m => m.BatchId ?? m.Id)
            .Select(g =>
            {
                var first = g.OrderBy(m => m.CreatedAt).First();
                var loan = first.ContainerLoan!;
                return new ContainerReturnResponse(
                    g.Key,
                    loan.CustomerId, loan.Customer.Name,
                    first.ToLocationId!.Value, first.ToLocation?.Name ?? string.Empty,
                    first.CreatedBy, first.Creator.Name,
                    loan.Note,
                    g.Any(m => m.IsReversed),
                    first.CreatedAt,
                    g.OrderBy(m => m.Product.Name)
                        .Select(m => new ContainerReturnItemResponse(
                            m.Id, m.ContainerLoanId!.Value, m.ProductId,
                            m.Product.Name, m.Product.Unit, m.Quantity))
                        .ToList());
            })
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

    /// <summary>
    /// Settlement gate for container writes (FR-STL-002), the same one stock writes use: no new loans or
    /// returns while an earlier business day is still waiting to be settled, and never into an approved day.
    /// </summary>
    private async Task<string?> EnsureDayOpenAsync(Guid userId)
    {
        var blocked = await guard.EnsureNewWorkAllowedAsync(userId);
        if (blocked is not null) return blocked;

        var businessDate = WibTimeZone.TodayWib();
        var locked = await guard.EnsureDayWritableAsync(userId, businessDate);
        if (locked is not null) return locked;

        await guard.TouchDayAsync(userId, businessDate);
        return null;
    }
}
