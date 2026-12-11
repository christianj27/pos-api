using Microsoft.EntityFrameworkCore;
using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.Transactions;
using Pos.Api.Models;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Services.Implementations;

public class TransactionService(AppDbContext db) : ITransactionService
{
    public async Task<IEnumerable<TransactionResponse>> GetAllAsync(Guid userId, string role, DateOnly? date)
    {
        var filter = date ?? WibTimeZone.TodayWib();
        var (start, end) = WibTimeZone.GetUtcDayBounds(filter);

        var q = db.Transactions
            .Include(t => t.Customer)
            .Include(t => t.Staff)
            .Include(t => t.Location)
            .Include(t => t.Items).ThenInclude(i => i.Product)
            .Where(t => t.CreatedAt >= start && t.CreatedAt < end);

        if (role is "kurir" or "kasir")
            q = q.Where(t => t.StaffId == userId);

        return await q
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => MapToResponse(t))
            .ToListAsync();
    }

    public async Task<TransactionDetailResponse?> GetByIdAsync(Guid id, Guid userId, string role)
    {
        var t = await db.Transactions
            .Include(t => t.Customer)
            .Include(t => t.Staff)
            .Include(t => t.Location)
            .Include(t => t.Items).ThenInclude(i => i.Product)
            .Include(t => t.Payments)
            .Include(t => t.StockMovements).ThenInclude(sm => sm.Product)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (t is null) return null;
        if (role is "kurir" or "kasir" && t.StaffId != userId) return null;

        // FR-TXN-008: read the empties received from the original receive/empty movements rather than the
        // negative loans — that includes anonymous returns (no loan) and skips the compensating loan rows a
        // cancellation adds, which are also negative.
        var containerReturns = t.StockMovements
            .Where(sm => sm.MovementType == MovementType.Receive
                         && sm.ContainerStatus == ContainerStatus.Empty
                         && !sm.IsReversal)
            .GroupBy(sm => new { sm.ProductId, sm.Product.Name })
            .Select(g => new ContainerReturnDetail(g.Key.ProductId, g.Key.Name, g.Sum(sm => sm.Quantity)))
            .OrderBy(r => r.ProductName)
            .ToList();

        return new TransactionDetailResponse(
            t.Id, t.TransactionType.ToString().ToLower(), t.Status.ToString().ToLower(),
            t.CustomerId, t.Customer?.Name, t.StaffId, t.Staff.Name,
            t.LocationId, t.Location.Name, t.PaymentMethod.ToString().ToLower(),
            t.Notes, t.CreatedAt,
            t.Items.Select(i => MapItemToResponse(i)),
            t.TotalAmount, t.PaidAmount, t.DebtAmount,
            t.Payments.Select(p => new PaymentDetailResponse(p.Id, p.Amount, p.Method.ToString().ToLower(), p.ReferenceNo, p.PaidAt)),
            containerReturns);
    }

    public async Task<(TransactionDetailResponse? Transaction, string? Error)> CreateAsync(
        CreateTransactionRequest request, Guid staffId, string role)
    {
        if (!Enum.TryParse<TransactionType>(request.TransactionType, ignoreCase: true, out var txType))
            return (null, "Tipe transaksi tidak valid.");

        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, ignoreCase: true, out var payMethod))
            return (null, "Metode pembayaran wajib dipilih.");

        if (!request.Items.Any())
            return (null, "Tambahkan minimal satu produk.");

        // Role enforcement
        if (role == "kurir" && txType != TransactionType.Delivery)
            return (null, "Tipe transaksi tidak valid untuk peran Anda.");
        if (role == "kasir" && txType != TransactionType.Counter)
            return (null, "Tipe transaksi tidak valid untuk peran Anda.");

        var totalAmount = request.Items.Sum(i => i.Quantity * i.UnitPrice);

        if (request.PaidAmount < 0 || request.PaidAmount > totalAmount)
            return (null, "Jumlah bayar tidak boleh melebihi total transaksi.");

        // Empty containers received (FR-CON-002): any active refillable product, not only those sold here.
        var containerReturns = request.ContainerReturns?.ToList() ?? [];
        if (containerReturns.Any(r => r.Quantity < 0))
            return (null, "Jumlah kembalian kontainer tidak boleh negatif.");
        containerReturns = containerReturns.Where(r => r.Quantity > 0).ToList();
        if (containerReturns.Count != 0)
        {
            var returnProductIds = containerReturns.Select(r => r.ProductId).Distinct().ToList();
            var refillableCount = await db.Products.CountAsync(p =>
                returnProductIds.Contains(p.Id) && p.IsActive && p.Category == ProductCategory.Refillable);
            if (refillableCount != returnProductIds.Count)
                return (null, "Kontainer kosong hanya berlaku untuk produk refillable yang aktif.");
        }

        await using var dbTx = await db.Database.BeginTransactionAsync();
        try
        {
            var transaction = new Transaction
            {
                TransactionType = txType,
                CustomerId = request.CustomerId,
                StaffId = staffId,
                LocationId = request.LocationId,
                Status = TransactionStatus.Completed,
                PaymentMethod = payMethod,
                TotalAmount = totalAmount,
                PaidAmount = request.PaidAmount,
                DebtAmount = totalAmount - request.PaidAmount,
                Notes = request.Notes,
                CompletedAt = DateTime.UtcNow
            };
            db.Transactions.Add(transaction);
            await db.SaveChangesAsync();

            // Items + dispatch stock movements
            foreach (var item in request.Items)
            {
                db.TransactionItems.Add(new TransactionItem
                {
                    TransactionId = transaction.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                });

                var product = await db.Products.FindAsync(item.ProductId);
                var containerStatus = product?.Category == ProductCategory.Refillable
                    ? ContainerStatus.Filled
                    : ContainerStatus.Na;

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.Dispatch,
                    ContainerStatus = containerStatus,
                    Quantity = item.Quantity,
                    FromLocationId = request.LocationId,
                    TransactionId = transaction.Id,
                    CreatedBy = staffId
                });

                // Container loan if refillable and customer selected
                if (product?.Category == ProductCategory.Refillable && request.CustomerId.HasValue)
                {
                    db.ContainerLoans.Add(new ContainerLoan
                    {
                        TransactionId = transaction.Id,
                        CustomerId = request.CustomerId.Value,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        CreatedBy = staffId
                    });
                }
            }

            // Payment record
            if (request.PaidAmount > 0)
            {
                db.Payments.Add(new Payment
                {
                    TransactionId = transaction.Id,
                    Amount = request.PaidAmount,
                    Method = payMethod
                });
            }

            // Container returns — the empty stock is always recorded; the customer's loan only when there
            // is a customer to track it against (anonymous walk-in exchange, FR-TXN-012).
            foreach (var ret in containerReturns)
            {
                if (request.CustomerId.HasValue)
                {
                    db.ContainerLoans.Add(new ContainerLoan
                    {
                        TransactionId = transaction.Id,
                        CustomerId = request.CustomerId.Value,
                        ProductId = ret.ProductId,
                        Quantity = -ret.Quantity,
                        CreatedBy = staffId
                    });
                }

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = ret.ProductId,
                    MovementType = MovementType.Receive,
                    ContainerStatus = ContainerStatus.Empty,
                    Quantity = ret.Quantity,
                    ToLocationId = request.LocationId,
                    TransactionId = transaction.Id,
                    CreatedBy = staffId
                });
            }

            // Debt payment
            if (request.DebtPaymentAmount.HasValue && request.DebtPaymentAmount > 0 && request.CustomerId.HasValue)
            {
                db.DebtPayments.Add(new DebtPayment
                {
                    CustomerId = request.CustomerId.Value,
                    Amount = request.DebtPaymentAmount.Value,
                    Method = payMethod,
                    TransactionId = transaction.Id,
                    CreatedBy = staffId
                });
            }

            await db.SaveChangesAsync();
            await dbTx.CommitAsync();

            var detail = await GetByIdAsync(transaction.Id, staffId, "owner");
            return (detail, null);
        }
        catch
        {
            await dbTx.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> UpdateStatusAsync(
        Guid id, UpdateTransactionStatusRequest request, Guid userId, string role)
    {
        if (!Enum.TryParse<TransactionStatus>(request.Status, ignoreCase: true, out var newStatus) ||
            newStatus != TransactionStatus.Cancelled)
            return (false, "Status yang valid hanya 'cancelled'.");

        var transaction = await db.Transactions
            .Include(t => t.Items).ThenInclude(i => i.Product)
            .Include(t => t.ContainerLoans)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (transaction is null) return (false, "Transaction not found.");
        if (transaction.Status == TransactionStatus.Cancelled) return (false, "Transaksi sudah dibatalkan.");

        var stockMovements = await db.StockMovements
            .Where(sm => sm.TransactionId == id).ToListAsync();

        if (role is not "owner")
            return (false, "Hanya owner yang dapat membatalkan transaksi.");

        // Empties received at creation, read before every movement is flagged below. One already reversed
        // (e.g. through the Riwayat tab before FR-CON-011 blocked it) must not be compensated twice.
        var containerReturnMovements = stockMovements
            .Where(sm => sm.MovementType == MovementType.Receive
                         && sm.ContainerStatus == ContainerStatus.Empty
                         && !sm.IsReversed && !sm.IsReversal)
            .ToList();

        await using var dbTx = await db.Database.BeginTransactionAsync();
        try
        {
            transaction.Status = TransactionStatus.Cancelled;

            // Update stock movements to mark as reversed
            foreach (var sm in stockMovements)
            {
                sm.IsReversed = true;
                db.StockMovements.Update(sm);
            }

            // Reverse dispatch movements ? receive back to source
            foreach (var item in transaction.Items)
            {
                var containerStatus = item.Product.Category == ProductCategory.Refillable
                    ? ContainerStatus.Filled
                    : ContainerStatus.Na;

                db.StockMovements.Add(new StockMovement
                {
                    ProductId = item.ProductId,
                    MovementType = MovementType.Receive,
                    ContainerStatus = containerStatus,
                    Quantity = item.Quantity,
                    ToLocationId = transaction.LocationId,
                    TransactionId = transaction.Id,
                    IsReversal = true,
                    CreatedBy = userId
                });
            }

            // Reverse container loans (positive loans → negative, container returns → positive)
            foreach (var loan in transaction.ContainerLoans.Where(l => !l.IsReversed).ToList())
            {
                db.ContainerLoans.Add(new ContainerLoan
                {
                    TransactionId = transaction.Id,
                    CustomerId = loan.CustomerId,
                    ProductId = loan.ProductId,
                    Quantity = -loan.Quantity,
                    CreatedBy = userId
                });
            }

            // Send the empties received back out of the location. Driven by the movements rather than the
            // loans so anonymous returns, which have no loan (FR-TXN-012), are reversed too.
            foreach (var ret in containerReturnMovements)
            {
                db.StockMovements.Add(new StockMovement
                {
                    ProductId = ret.ProductId,
                    MovementType = MovementType.Dispatch,
                    ContainerStatus = ContainerStatus.Empty,
                    Quantity = ret.Quantity,
                    FromLocationId = ret.ToLocationId ?? transaction.LocationId,
                    TransactionId = transaction.Id,
                    IsReversal = true,
                    CreatedBy = userId
                });
            }

            await db.SaveChangesAsync();
            await dbTx.CommitAsync();
            return (true, null);
        }
        catch
        {
            await dbTx.RollbackAsync();
            throw;
        }
    }

    private static TransactionResponse MapToResponse(Transaction t) =>
        new(t.Id, t.TransactionType.ToString().ToLower(), t.CustomerId, t.Customer?.Name,
            t.StaffId, t.Staff.Name, t.LocationId, t.Location.Name,
            t.Status.ToString().ToLower(), t.PaymentMethod.ToString().ToLower(),
            t.TotalAmount, t.PaidAmount, t.DebtAmount, t.Notes, t.CreatedAt,
            t.Items.Select(i => MapItemToResponse(i)));

    private static TransactionItemResponse MapItemToResponse(TransactionItem i) =>
        new(i.Id, i.ProductId, i.Product.Name, i.Product.Unit,
            i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice);
}
