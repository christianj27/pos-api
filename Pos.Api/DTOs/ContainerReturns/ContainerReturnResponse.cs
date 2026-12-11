namespace Pos.Api.DTOs.ContainerReturns;

/// <param name="MovementId">
/// The item's <c>receive</c>/<c>empty</c> stock movement. Passing any of a return's movement ids to
/// <c>POST /api/stock/movements/{id}/reverse</c> cancels the whole return (owner only).
/// </param>
public record ContainerReturnItemResponse(
    Guid MovementId,
    Guid ContainerLoanId,
    Guid ProductId,
    string ProductName,
    string ProductUnit,
    int Quantity
);

/// <summary>FR-CON-008 — one return without a sale, i.e. one movement batch.</summary>
public record ContainerReturnResponse(
    Guid BatchId,
    Guid CustomerId,
    string CustomerName,
    Guid LocationId,
    string LocationName,
    Guid StaffId,
    string StaffName,
    string? Note,
    bool IsReversed,
    DateTime CreatedAt,
    IEnumerable<ContainerReturnItemResponse> Items
);
