using Microsoft.EntityFrameworkCore;
using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.Customers;
using Pos.Api.Models;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Services.Implementations;

public class CustomerService(AppDbContext db) : ICustomerService
{
    public async Task<IEnumerable<CustomerResponse>> GetAllAsync(bool activeOnly = true, string? userRole = null)
    {
        var q = db.Customers.AsQueryable();
        if (userRole != "owner") q = q.Where(c => !c.IsConfidential);
        if (activeOnly) q = q.Where(c => c.IsActive);

        var customers = await q.OrderBy(c => c.IsActive ? 0 : 1).ThenBy(c => c.Name).ToListAsync();
        var customerIds = customers.Select(c => c.Id).ToList();

        var totalDebts = await db.Transactions
            .Where(t => customerIds.Contains(t.CustomerId!.Value) && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .GroupBy(t => t.CustomerId!.Value)
            .Select(g => new { CustomerId = g.Key, Total = g.Sum(t => t.DebtAmount) })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Total);

        var totalPaid = await db.DebtPayments
            .Include(dp => dp.Transaction)
            .Where(dp => customerIds.Contains(dp.CustomerId) && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .GroupBy(dp => dp.CustomerId)
            .Select(g => new { CustomerId = g.Key, Total = g.Sum(dp => dp.Amount) })
            .ToDictionaryAsync(x => x.CustomerId, x => x.Total);

        return customers.Select(c =>
        {
            var debt = totalDebts.GetValueOrDefault(c.Id, 0m);
            var paid = totalPaid.GetValueOrDefault(c.Id, 0m);
            return MapToResponse(c, c.InitialDebt + debt - paid);
        });
    }

    public async Task<CustomerResponse?> GetByIdAsync(Guid id)
    {
        var c = await db.Customers.FindAsync(id);
        if (c is null) return null;

        var totalDebt = await db.Transactions
            .Where(t => t.CustomerId == id && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .SumAsync(t => t.DebtAmount);
        var totalPaid = await db.DebtPayments
            .Include(dp => dp.Transaction)
            .Where(dp => dp.CustomerId == id && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .SumAsync(dp => dp.Amount);

        return MapToResponse(c, c.InitialDebt + totalDebt - totalPaid);
    }

    public async Task<(CustomerResponse? Customer, string? Error)> CreateAsync(CreateCustomerRequest request)
    {
        if (request.InitialDebt.HasValue && request.InitialDebt.Value < 0)
            return (null, "Saldo awal hutang tidak boleh negatif.");

        var customer = new Customer
        {
            Name = request.Name.Trim(),
            Phone = request.Phone?.Trim(),
            Address = request.Address?.Trim(),
            InitialDebt = request.InitialDebt ?? 0m,
            IsConfidential = request.IsConfidential ?? false
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return (MapToResponse(customer, customer.InitialDebt), null);
    }

    public async Task<(CustomerResponse? Customer, string? Error)> UpdateAsync(Guid id, UpdateCustomerRequest request)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return (null, "Customer not found.");

        if (request.InitialDebt.HasValue && request.InitialDebt.Value < 0)
            return (null, "Saldo awal hutang tidak boleh negatif.");

        customer.Name = request.Name.Trim();
        customer.Phone = request.Phone?.Trim();
        customer.Address = request.Address?.Trim();
        customer.IsActive = request.IsActive;
        if (request.InitialDebt.HasValue)
            customer.InitialDebt = request.InitialDebt.Value;
        if (request.IsConfidential.HasValue)
            customer.IsConfidential = request.IsConfidential.Value;
        await db.SaveChangesAsync();

        var totalDebt = await db.Transactions
            .Where(t => t.CustomerId == id && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .SumAsync(t => t.DebtAmount);
        var totalPaid = await db.DebtPayments
            .Include(dp => dp.Transaction)
            .Where(dp => dp.CustomerId == id && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .SumAsync(dp => dp.Amount);

        return (MapToResponse(customer, customer.InitialDebt + totalDebt - totalPaid), null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(Guid id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return (false, "Customer not found.");

        // Soft delete: the row is retained so historical transactions, debt history,
        // container loans and customer pricing remain intact.
        customer.IsActive = false;
        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<CustomerPricingResponse?> GetPricingAsync(Guid customerId)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null) return null;

        var products = await db.Products.Where(p => p.IsActive).ToListAsync();
        var pricings = await db.CustomerPricings
            .Where(cp => cp.CustomerId == customerId)
            .ToDictionaryAsync(cp => cp.ProductId, cp => cp.CustomPrice);

        var items = products.Select(p => new CustomerPricingItemResponse(
            p.Id, p.Name, p.Unit, p.BasePrice,
            pricings.TryGetValue(p.Id, out var cp) ? cp : null));

        return new CustomerPricingResponse(customerId, customer.Name, items);
    }

    public async Task<(bool Success, string? Error)> UpdatePricingAsync(Guid customerId, UpdateCustomerPricingRequest request)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null) return (false, "Customer not found.");

        var existing = await db.CustomerPricings
            .Where(cp => cp.CustomerId == customerId)
            .ToListAsync();
        db.CustomerPricings.RemoveRange(existing);

        foreach (var item in request.Items)
        {
            if (item.CustomPrice.HasValue && item.CustomPrice.Value > 0)
            {
                db.CustomerPricings.Add(new CustomerPricing
                {
                    CustomerId = customerId,
                    ProductId = item.ProductId,
                    CustomPrice = item.CustomPrice.Value
                });
            }
        }

        await db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<ProductCustomerPricingResponse?> GetPricingByProductAsync(Guid productId)
    {
        var product = await db.Products.FindAsync(productId);
        if (product is null) return null;

        var items = await db.CustomerPricings
            .Where(cp => cp.ProductId == productId && cp.Customer.IsActive)
            .OrderBy(cp => cp.Customer.Name)
            .Select(cp => new ProductCustomerPricingItem(
                cp.CustomerId, cp.Customer.Name, cp.Customer.IsConfidential, cp.CustomPrice))
            .ToListAsync();

        return new ProductCustomerPricingResponse(product.Id, product.Name, product.Unit, product.BasePrice, items);
    }

    public async Task<(BulkAdjustCustomerPricingResponse? Result, string? Error)> BulkAdjustPricingAsync(
        BulkAdjustCustomerPricingRequest request)
    {
        var product = await db.Products.FindAsync(request.ProductId);
        if (product is null) return (null, "Produk tidak ditemukan.");
        if (!product.IsActive) return (null, "Produk tidak aktif.");
        if (request.Amount == 0) return (null, "Nominal penyesuaian tidak boleh nol.");

        var customerIds = (request.CustomerIds ?? []).Distinct().ToList();
        if (customerIds.Count == 0) return (null, "Pilih minimal satu pelanggan.");

        var pricings = await db.CustomerPricings
            .Include(cp => cp.Customer)
            .Where(cp => cp.ProductId == request.ProductId
                && customerIds.Contains(cp.CustomerId)
                && cp.Customer.IsActive)
            .OrderBy(cp => cp.Customer.Name)
            .ToListAsync();

        if (pricings.Count != customerIds.Count)
            return (null, "Sebagian pelanggan tidak memiliki harga khusus untuk produk ini.");

        var invalid = pricings.FirstOrDefault(cp => cp.CustomPrice + request.Amount <= 0);
        if (invalid is not null)
            return (null, $"Harga khusus {invalid.Customer.Name} akan menjadi Rp 0 atau kurang.");

        var items = new List<BulkAdjustCustomerPricingItem>();
        foreach (var cp in pricings)
        {
            var oldPrice = cp.CustomPrice;
            cp.CustomPrice = oldPrice + request.Amount;
            items.Add(new BulkAdjustCustomerPricingItem(cp.CustomerId, cp.Customer.Name, oldPrice, cp.CustomPrice));
        }

        await db.SaveChangesAsync();
        return (new BulkAdjustCustomerPricingResponse(items.Count, items), null);
    }

    public async Task<CustomerDebtSummaryResponse?> GetDebtAsync(Guid customerId)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null) return null;

        var totalDebt = await db.Transactions
            .Where(t => t.CustomerId == customerId && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .SumAsync(t => t.DebtAmount);

        var totalPaid = await db.DebtPayments
            .Include(dp => dp.Transaction)
            .Where(dp => dp.CustomerId == customerId && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .SumAsync(dp => dp.Amount);

        return new CustomerDebtSummaryResponse(customerId, customer.Name, customer.InitialDebt + totalDebt - totalPaid);
    }

    public async Task<ContainerLoanSummaryResponse?> GetContainerLoansAsync(Guid customerId, string? userRole)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null || (customer.IsConfidential && userRole != "owner")) return null;

        // Grouped in memory (one customer's rows are few), like the dashboard's container section: filtering a
        // constructed record after GroupBy cannot be translated to SQL.
        var rows = await db.ContainerLoans
            .Where(cl => cl.CustomerId == customerId && !cl.IsReversed)
            .Select(cl => new { cl.ProductId, cl.Product.Name, cl.Product.Unit, cl.Quantity })
            .ToListAsync();

        var loans = rows
            .GroupBy(r => new { r.ProductId, r.Name, r.Unit })
            .Select(g => new ContainerLoanNetItem(g.Key.ProductId, g.Key.Name, g.Key.Unit, g.Sum(r => r.Quantity)))
            .Where(item => item.NetQuantity != 0)
            .OrderBy(item => item.ProductName)
            .ToList();

        return new ContainerLoanSummaryResponse(customerId, customer.Name, loans);
    }

    public async Task<CustomerDebtHistoryResponse?> GetDebtHistoryAsync(Guid customerId)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null) return null;

        var totalDebt = await db.Transactions
            .Where(t => t.CustomerId == customerId && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .SumAsync(t => t.DebtAmount);
        var totalPaid = await db.DebtPayments
            .Include(dp => dp.Transaction)
            .Where(dp => dp.CustomerId == customerId && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .SumAsync(dp => dp.Amount);

        var debtTxns = await db.Transactions
            .Include(t => t.Staff)
            .Where(t => t.CustomerId == customerId
                        && t.DebtAmount > 0
                        && t.Status != Data.Enums.TransactionStatus.Cancelled)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new DebtTransactionItem(
                t.Id, t.CreatedAt, t.TransactionType.ToString().ToLower(),
                t.TotalAmount, t.PaidAmount, t.DebtAmount, t.Staff.Name))
            .ToListAsync();

        var payments = await db.DebtPayments
            .Include(dp => dp.Creator)
            .Include(dp => dp.Transaction)
            .Where(dp => dp.CustomerId == customerId && (dp.Transaction == null || dp.Transaction.Status != Data.Enums.TransactionStatus.Cancelled))
            .OrderByDescending(dp => dp.CreatedAt)
            .Select(dp => new DebtPaymentHistoryItem(dp.Id, dp.Amount, dp.Note, dp.Creator.Name, dp.CreatedAt))
            .ToListAsync();

        return new CustomerDebtHistoryResponse(customerId, customer.Name, customer.InitialDebt, customer.InitialDebt + totalDebt - totalPaid, debtTxns, payments);
    }

    /// <summary>
    /// FR-CST-011 "Pergerakan Stok" per customer — per-product totals for an inclusive WIB date range.
    /// <c>StockMovement</c> has no customer column of its own, so a movement belongs to
    /// <paramref name="customerId"/> through its transaction or, when it has none, through its container
    /// loan (FR-CON-011 — the empties of a return without a sale).
    /// Terjual:      dispatch movements. Refillable = filled container qty; simple = all dispatch qty.
    /// Dikembalikan: inbound empty-container movements (container returns written by <c>TransactionService</c>
    ///               or by a return without a sale) — a customer only ever hands back empty containers.
    ///               Owner manual loans are <c>adjustment</c> movements, so they never count.
    /// Cancelled movements (is_reversed / is_reversal) are excluded; zero-activity products are omitted.
    /// </summary>
    public async Task<CustomerStockSummaryResponse?> GetStockSummaryAsync(
        Guid customerId, string period, DateOnly rangeStart, DateOnly rangeEnd)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null) return null;

        var (start, _) = WibTimeZone.GetUtcDayBounds(rangeStart);
        var (_, end) = WibTimeZone.GetUtcDayBounds(rangeEnd);

        var movements = await db.StockMovements
            .Include(m => m.Product)
            .Include(m => m.Transaction)
            .Include(m => m.ContainerLoan)
            .Include(m => m.Creator)
            .Where(m => ((m.Transaction != null && m.Transaction.CustomerId == customerId)
                         || (m.TransactionId == null && m.ContainerLoan != null && m.ContainerLoan.CustomerId == customerId))
                        && m.CreatedAt >= start && m.CreatedAt < end
                        && !m.IsReversed && !m.IsReversal)
            .ToListAsync();

        var items = movements
            .GroupBy(m => new { m.ProductId, m.Product.Name, m.Product.Unit, m.Product.Category })
            .Select(pg =>
            {
                var isRefillable = pg.Key.Category == ProductCategory.Refillable;

                var totalSold = isRefillable
                    ? pg.Where(m => m.MovementType == MovementType.Dispatch
                                 && m.ContainerStatus == ContainerStatus.Filled)
                        .Sum(m => m.Quantity)
                    : pg.Where(m => m.MovementType == MovementType.Dispatch)
                        .Sum(m => m.Quantity);

                var totalReturned = pg.Where(m => m.MovementType == MovementType.Receive
                                               && m.ContainerStatus == ContainerStatus.Empty)
                                      .Sum(m => m.Quantity);

                var staff = pg.GroupBy(m => new { m.CreatedBy, m.Creator.Name })
                    .Select(sg =>
                    {
                        var staffSold = isRefillable
                            ? sg.Where(m => m.MovementType == MovementType.Dispatch
                                         && m.ContainerStatus == ContainerStatus.Filled)
                                .Sum(m => m.Quantity)
                            : sg.Where(m => m.MovementType == MovementType.Dispatch)
                                .Sum(m => m.Quantity);

                        var staffReturned = sg.Where(m => m.MovementType == MovementType.Receive
                                                       && m.ContainerStatus == ContainerStatus.Empty)
                                              .Sum(m => m.Quantity);

                        return new CustomerStockStaffItem(sg.Key.CreatedBy, sg.Key.Name, staffSold, staffReturned);
                    })
                    .Where(s => s.Sold > 0 || s.Returned > 0)
                    .OrderByDescending(s => s.Sold)
                    .ThenBy(s => s.StaffName)
                    .ToList();

                return new CustomerStockProductItem(
                    pg.Key.ProductId,
                    pg.Key.Name,
                    pg.Key.Unit,
                    pg.Key.Category.ToString().ToLower(),
                    totalSold,
                    totalReturned,
                    staff);
            })
            .Where(s => s.TotalSold > 0 || s.TotalReturned > 0)
            .OrderBy(s => s.ProductName)
            .ToList();

        return new CustomerStockSummaryResponse(
            customerId,
            customer.Name,
            period,
            rangeStart.ToString("yyyy-MM-dd"),
            rangeEnd.ToString("yyyy-MM-dd"),
            items);
    }

    /// <summary>
    /// FR-CON-010 "Riwayat Kontainer" — the customer's container ledger for an inclusive WIB date range:
    /// opening/closing balance per product and every loan/return inside the range with its running balance.
    /// Only effective loans count (not reversed, not from a cancelled transaction), so the closing balance
    /// equals the net of <see cref="GetContainerLoansAsync"/> and a cancelled transaction's compensating rows
    /// never appear.
    /// </summary>
    public async Task<CustomerContainerHistoryResponse?> GetContainerHistoryAsync(
        Guid customerId, string period, DateOnly rangeStart, DateOnly rangeEnd, string? userRole)
    {
        var customer = await db.Customers.FindAsync(customerId);
        if (customer is null || (customer.IsConfidential && userRole != "owner")) return null;

        var (start, _) = WibTimeZone.GetUtcDayBounds(rangeStart);
        var (_, end) = WibTimeZone.GetUtcDayBounds(rangeEnd);

        var loans = await db.ContainerLoans
            .Include(cl => cl.Product)
            .Include(cl => cl.Creator)
            .Include(cl => cl.Transaction!).ThenInclude(t => t.Location)
            .Where(cl => cl.CustomerId == customerId
                         && !cl.IsReversed
                         && cl.CreatedAt < end
                         && (cl.Transaction == null || cl.Transaction.Status != TransactionStatus.Cancelled))
            .ToListAsync();

        // A loan without a transaction takes its source and location from the stock movement linked to it.
        var standaloneIds = loans.Where(l => l.TransactionId == null).Select(l => l.Id).ToList();
        var movementByLoan = (await db.StockMovements
                .Include(m => m.ToLocation)
                .Include(m => m.FromLocation)
                .Where(m => m.ContainerLoanId != null
                            && standaloneIds.Contains(m.ContainerLoanId.Value)
                            && !m.IsReversal)
                .ToListAsync())
            .GroupBy(m => m.ContainerLoanId!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        var balances = new Dictionary<Guid, int>();
        var opening = new Dictionary<Guid, int>();
        var events = new List<ContainerHistoryEventItem>();

        // Chronological; on a tie a loan (+) comes before a return (−), as in a sale that takes empties back.
        foreach (var loan in loans.OrderBy(l => l.CreatedAt).ThenByDescending(l => l.Quantity))
        {
            var balance = balances.GetValueOrDefault(loan.ProductId) + loan.Quantity;
            balances[loan.ProductId] = balance;

            if (loan.CreatedAt < start)
            {
                opening[loan.ProductId] = balance;
                continue;
            }

            movementByLoan.TryGetValue(loan.Id, out var movement);
            var source = loan.TransactionId.HasValue
                ? "transaction"
                : movement?.MovementType == MovementType.Receive ? "return" : "manual";
            var locationName = loan.Transaction?.Location?.Name
                               ?? movement?.ToLocation?.Name
                               ?? movement?.FromLocation?.Name;

            events.Add(new ContainerHistoryEventItem(
                loan.Id, loan.CreatedAt, loan.ProductId, loan.Product.Name, loan.Product.Unit,
                loan.Quantity, source, loan.TransactionId, locationName, loan.Creator.Name, loan.Note, balance));
        }

        var products = loans
            .GroupBy(l => new { l.ProductId, l.Product.Name, l.Product.Unit })
            .Select(g => new ContainerHistoryProductItem(
                g.Key.ProductId, g.Key.Name, g.Key.Unit,
                opening.GetValueOrDefault(g.Key.ProductId),
                balances.GetValueOrDefault(g.Key.ProductId)))
            .Where(p => p.OpeningBalance != 0 || p.ClosingBalance != 0 || events.Any(e => e.ProductId == p.ProductId))
            .OrderBy(p => p.ProductName)
            .ToList();

        events.Reverse(); // newest first

        return new CustomerContainerHistoryResponse(
            customerId, customer.Name, period,
            rangeStart.ToString("yyyy-MM-dd"), rangeEnd.ToString("yyyy-MM-dd"),
            products, events);
    }

    private static CustomerResponse MapToResponse(Customer c, decimal outstandingDebt) =>
        new(c.Id, c.Name, c.Phone, c.Address, c.IsActive, c.IsConfidential, c.CreatedAt, outstandingDebt);
}
