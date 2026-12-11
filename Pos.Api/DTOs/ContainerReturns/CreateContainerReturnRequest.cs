namespace Pos.Api.DTOs.ContainerReturns;

public record ContainerReturnItemRequest(
    Guid ProductId,
    int Quantity
);

/// <summary>
/// FR-CON-008 — empty containers a customer hands back without a sale. Quantities are positive;
/// the service stores them as negative container loans.
/// </summary>
public record CreateContainerReturnRequest(
    Guid CustomerId,
    Guid LocationId,
    IEnumerable<ContainerReturnItemRequest>? Items,
    string? Note
);
