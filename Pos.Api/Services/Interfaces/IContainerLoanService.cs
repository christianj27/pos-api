using Pos.Api.DTOs.ContainerLoans;
using Pos.Api.DTOs.ContainerReturns;

namespace Pos.Api.Services.Interfaces;

public interface IContainerLoanService
{
    Task<IEnumerable<ContainerLoanResponse>> GetAllAsync(Guid? customerId);
    Task<(ContainerLoanResponse? Loan, string? Error)> CreateAsync(CreateContainerLoanRequest request, Guid createdBy);
    Task<(IEnumerable<ContainerLoanResponse>? Loans, string? Error)> CreateBulkAsync(BulkCreateContainerLoanRequest request, Guid createdBy);

    /// <summary>
    /// FR-CON-008 — records empty containers a customer hands back without a sale: per item one negative
    /// <c>ContainerLoan</c> and one <c>receive</c>/<c>empty</c> movement linked to it, sharing one batch.
    /// </summary>
    Task<(ContainerReturnResponse? Return, string? Error)> CreateReturnAsync(
        CreateContainerReturnRequest request, Guid userId, string role);

    /// <summary>
    /// FR-CON-008 — returns without a sale recorded on a WIB day (default today), grouped per batch.
    /// Kurir/kasir only see their own.
    /// </summary>
    Task<IEnumerable<ContainerReturnResponse>> GetReturnsAsync(Guid userId, string role, DateOnly? date);
}
