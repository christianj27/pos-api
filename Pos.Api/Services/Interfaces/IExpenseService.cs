using Pos.Api.DTOs.Expenses;

namespace Pos.Api.Services.Interfaces;

/// <summary>
/// Operational expenses (FR-CSH-006). The owner manages every expense; a kurir/kasir manages only their own,
/// with the category and date limits of FR-STL-014. <c>role</c> is the caller's role claim.
/// </summary>
public interface IExpenseService
{
    /// <summary>
    /// Lists expenses recorded for the given business date (defaults to today WIB). A kurir/kasir only ever
    /// sees their own; <paramref name="userId"/> narrows the owner's list to one user.
    /// </summary>
    Task<IEnumerable<ExpenseResponse>> GetAllAsync(DateOnly? date, Guid callerId, string role, Guid? userId = null);

    Task<(ExpenseResponse? Expense, string? Error)> CreateAsync(
        CreateExpenseRequest request, Guid createdBy, string role);

    Task<(ExpenseResponse? Expense, bool NotFound, string? Error)> UpdateAsync(
        Guid id, UpdateExpenseRequest request, Guid callerId, string role);

    Task<(bool Success, bool NotFound, string? Error)> DeleteAsync(Guid id, Guid callerId, string role);
}
