namespace Pos.Api.DTOs.Customers;

/// <summary>FR-CON-010 — a product's container balance at the start and end of the period.</summary>
public record ContainerHistoryProductItem(
    Guid ProductId,
    string ProductName,
    string ProductUnit,
    int OpeningBalance,
    int ClosingBalance
);

/// <param name="Quantity">Signed: positive = containers lent to the customer, negative = returned.</param>
/// <param name="Source"><c>transaction</c>, <c>return</c> (FR-CON-008) or <c>manual</c> (FR-CON-006).</param>
/// <param name="BalanceAfter">The customer's net balance for this product right after the event.</param>
public record ContainerHistoryEventItem(
    Guid Id,
    DateTime CreatedAt,
    Guid ProductId,
    string ProductName,
    string ProductUnit,
    int Quantity,
    string Source,
    Guid? TransactionId,
    string? LocationName,
    string StaffName,
    string? Note,
    int BalanceAfter
);

/// <summary>
/// FR-CON-010 — "Riwayat Kontainer": the customer's container ledger for a resolved period.
/// Only effective loans count (not reversed, not from a cancelled transaction), so the closing
/// balance always equals the net balance of <c>GET /api/customers/{id}/container-loans</c>.
/// </summary>
public record CustomerContainerHistoryResponse(
    Guid CustomerId,
    string CustomerName,
    string Period,
    string StartDate,
    string EndDate,
    IEnumerable<ContainerHistoryProductItem> Products,
    IEnumerable<ContainerHistoryEventItem> Events
);
