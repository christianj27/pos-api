using Microsoft.EntityFrameworkCore;
using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.Expenses;
using Pos.Api.Models;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Services.Implementations;

public class ExpenseService(AppDbContext db, ISettlementGuard guard) : IExpenseService
{
    private const string NotFoundError = "Pengeluaran tidak ditemukan.";
    private const string NotOwnExpenseError = "Anda hanya dapat mengubah atau menghapus pengeluaran Anda sendiri.";
    private const string OwnerOnlyCategoryError = "Kategori pengeluaran ini hanya dapat dicatat oleh owner.";
    private const string StaffDateError =
        "Pengeluaran hanya dapat dicatat untuk hari ini atau hari kerja yang settlement-nya belum disetujui.";

    public async Task<IEnumerable<ExpenseResponse>> GetAllAsync(
        DateOnly? date, Guid callerId, string role, Guid? userId = null)
    {
        var filter = date ?? WibTimeZone.TodayWib();

        var query = db.Expenses
            .Include(e => e.Creator)
            .Where(e => e.ExpenseDate == filter);

        // A kurir/kasir only ever sees their own expenses; user_id is an owner-only filter.
        if (!IsOwner(role))
            query = query.Where(e => e.CreatedBy == callerId);
        else if (userId.HasValue)
            query = query.Where(e => e.CreatedBy == userId.Value);

        var expenses = await query
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        return expenses.Select(e => Map(e, e.Creator.Name)).ToList();
    }

    public async Task<(ExpenseResponse? Expense, string? Error)> CreateAsync(
        CreateExpenseRequest request, Guid createdBy, string role)
    {
        var error = Validate(request.Category, request.Description, request.Amount, request.ExpenseDate, out var category);
        if (error is not null) return (null, error);

        if (!IsOwner(role))
        {
            if (!category.IsAllowedForStaff()) return (null, OwnerOnlyCategoryError);

            var dateError = await EnsureStaffDateAllowedAsync(createdBy, request.ExpenseDate);
            if (dateError is not null) return (null, dateError);
        }

        // Gate B: a back-dated expense must not change a business date the owner already approved.
        var dayLock = await guard.EnsureDayWritableAsync(createdBy, request.ExpenseDate);
        if (dayLock is not null) return (null, dayLock);

        await guard.TouchDayAsync(createdBy, request.ExpenseDate);

        var expense = new Expense
        {
            Category = category,
            Description = request.Description.Trim(),
            Amount = request.Amount,
            ExpenseDate = request.ExpenseDate,
            CreatedBy = createdBy
        };
        db.Expenses.Add(expense);
        await db.SaveChangesAsync();

        var creator = await db.Users.FindAsync(createdBy);
        return (Map(expense, creator?.Name ?? string.Empty), null);
    }

    public async Task<(ExpenseResponse? Expense, bool NotFound, string? Error)> UpdateAsync(
        Guid id, UpdateExpenseRequest request, Guid callerId, string role)
    {
        var expense = await db.Expenses.Include(e => e.Creator).FirstOrDefaultAsync(e => e.Id == id);
        if (expense is null) return (null, true, NotFoundError);

        if (!IsOwner(role) && expense.CreatedBy != callerId) return (null, false, NotOwnExpenseError);

        var error = Validate(request.Category, request.Description, request.Amount, request.ExpenseDate, out var category);
        if (error is not null) return (null, false, error);

        var dateChanged = request.ExpenseDate != expense.ExpenseDate;

        if (!IsOwner(role))
        {
            if (!category.IsAllowedForStaff()) return (null, false, OwnerOnlyCategoryError);

            // Fixing an expense in place is a correction, so only moving it to another day is checked like a
            // new expense (FR-STL-014).
            if (dateChanged)
            {
                var dateError = await EnsureStaffDateAllowedAsync(callerId, request.ExpenseDate);
                if (dateError is not null) return (null, false, dateError);
            }
        }

        // Moving an expense must not touch an approved day at either end.
        var fromLock = await guard.EnsureDayWritableAsync(expense.CreatedBy, expense.ExpenseDate);
        if (fromLock is not null) return (null, false, fromLock);

        var toLock = await guard.EnsureDayWritableAsync(expense.CreatedBy, request.ExpenseDate);
        if (toLock is not null) return (null, false, toLock);

        // The expense now counts on the new day's settlement, so that day needs a row to be closed.
        if (dateChanged) await guard.TouchDayAsync(expense.CreatedBy, request.ExpenseDate);

        expense.Category = category;
        expense.Description = request.Description.Trim();
        expense.Amount = request.Amount;
        expense.ExpenseDate = request.ExpenseDate;
        await db.SaveChangesAsync();

        return (Map(expense, expense.Creator.Name), false, null);
    }

    public async Task<(bool Success, bool NotFound, string? Error)> DeleteAsync(Guid id, Guid callerId, string role)
    {
        var expense = await db.Expenses.FindAsync(id);
        if (expense is null) return (false, true, NotFoundError);

        if (!IsOwner(role) && expense.CreatedBy != callerId) return (false, false, NotOwnExpenseError);

        // Gate B: deleting an expense changes that day's cash, so an approved day is protected.
        var dayLock = await guard.EnsureDayWritableAsync(expense.CreatedBy, expense.ExpenseDate);
        if (dayLock is not null) return (false, false, dayLock);

        db.Expenses.Remove(expense);
        await db.SaveChangesAsync();
        return (true, false, null);
    }

    private static bool IsOwner(string role) => role == "owner";

    /// <summary>
    /// FR-STL-014: a kurir/kasir records today's expenses as new work (Gate A applies), or repairs an earlier day
    /// that already has an unapproved settlement row. Back-dating into a day without a row is refused, because it
    /// would open a new pending day behind the user's back. An approved day is left to Gate B.
    /// </summary>
    private async Task<string?> EnsureStaffDateAllowedAsync(Guid userId, DateOnly expenseDate)
    {
        if (expenseDate == WibTimeZone.TodayWib())
            return await guard.EnsureNewWorkAllowedAsync(userId);

        var hasSettlementRow = await db.DailySettlements
            .AnyAsync(s => s.UserId == userId && s.BusinessDate == expenseDate);

        return hasSettlementRow ? null : StaffDateError;
    }

    private static string? Validate(
        string? category, string? description, decimal amount, DateOnly expenseDate,
        out ExpenseCategory parsedCategory)
    {
        parsedCategory = ExpenseCategory.Other;

        if (string.IsNullOrWhiteSpace(category))
            return "Kategori pengeluaran wajib dipilih.";

        if (!ExpenseCategoryExtensions.TryParseApiValue(category, out parsedCategory))
            return "Kategori pengeluaran tidak valid.";

        if (string.IsNullOrWhiteSpace(description))
            return "Deskripsi pengeluaran wajib diisi.";

        if (description.Trim().Length > 255)
            return "Deskripsi pengeluaran tidak boleh lebih dari 255 karakter.";

        if (amount <= 0)
            return "Jumlah pengeluaran harus berupa angka positif.";

        if (expenseDate > WibTimeZone.TodayWib())
            return "Tanggal pengeluaran tidak boleh di masa depan.";

        return null;
    }

    private static ExpenseResponse Map(Expense expense, string createdByName) =>
        new(expense.Id, expense.Category.ToApiValue(), expense.Description, expense.Amount,
            expense.ExpenseDate, createdByName, expense.CreatedAt);
}
