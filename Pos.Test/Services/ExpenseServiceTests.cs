using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.Expenses;
using Pos.Api.Models;
using Pos.Api.Services.Implementations;
using Pos.Test.Helpers;

namespace Pos.Test.Services;

public class ExpenseServiceTests
{
    private readonly AppDbContext _db;
    private readonly ExpenseService _sut;

    private const string Owner = "owner";
    private const string Kurir = "kurir";

    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid KurirId = Guid.NewGuid();
    private static readonly Guid OtherKurirId = Guid.NewGuid();
    private static readonly DateOnly Today = Pos.Api.Services.WibTimeZone.TodayWib();

    public ExpenseServiceTests()
    {
        _db = DbContextFactory.Create(Guid.NewGuid().ToString());
        _sut = new ExpenseService(_db, DbContextFactory.CreateGuard(_db));

        _db.Users.AddRange(
            new User
            {
                Id = OwnerId, Name = "Budi", Username = "owner",
                PasswordHash = "x", Role = UserRole.Owner, IsActive = true
            },
            new User
            {
                Id = KurirId, Name = "Andi", Username = "kurir1",
                PasswordHash = "x", Role = UserRole.Kurir, IsActive = true
            },
            new User
            {
                Id = OtherKurirId, Name = "Rudi", Username = "kurir2",
                PasswordHash = "x", Role = UserRole.Kurir, IsActive = true
            });
        _db.SaveChanges();
    }

    /// <summary>A service whose guard enforces Gate A, so a pending earlier day blocks new work.</summary>
    private ExpenseService EnforcingSut() =>
        new(_db, DbContextFactory.CreateGuard(_db, Today.AddDays(-30)));

    private void AddSettlement(Guid userId, DateOnly businessDate, SettlementStatus status)
    {
        _db.DailySettlements.Add(new DailySettlement { UserId = userId, BusinessDate = businessDate, Status = status });
        _db.SaveChanges();
    }

    private Expense AddExpense(Guid createdBy, DateOnly expenseDate, string description = "Isi bensin")
    {
        var expense = new Expense
        {
            Category = ExpenseCategory.Fuel,
            Description = description,
            Amount = 50000m,
            ExpenseDate = expenseDate,
            CreatedBy = createdBy
        };
        _db.Expenses.Add(expense);
        _db.SaveChanges();
        return expense;
    }

    private static CreateExpenseRequest Request(
        string category = "fuel",
        string description = "Isi bensin truk",
        decimal amount = 75000m,
        DateOnly? expenseDate = null) =>
        new(category, description, amount, expenseDate ?? Today);

    // ── Create ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsExpenseAndPersists()
    {
        var (expense, error) = await _sut.CreateAsync(Request(), OwnerId, Owner);

        Assert.Null(error);
        Assert.NotNull(expense);
        Assert.Equal("fuel", expense!.Category);
        Assert.Equal("Isi bensin truk", expense.Description);
        Assert.Equal(75000m, expense.Amount);
        Assert.Equal(Today, expense.ExpenseDate);
        Assert.Equal("Budi", expense.CreatedByName);
        Assert.Single(_db.Expenses);
    }

    [Theory]
    [InlineData("fuel", ExpenseCategory.Fuel)]
    [InlineData("dues", ExpenseCategory.Dues)]
    [InlineData("electricity", ExpenseCategory.Electricity)]
    [InlineData("gallon_cap", ExpenseCategory.GallonCap)]
    [InlineData("cleaning", ExpenseCategory.Cleaning)]
    [InlineData("salary", ExpenseCategory.Salary)]
    [InlineData("other", ExpenseCategory.Other)]
    public async Task CreateAsync_ParsesAllApiCategoryValues(string apiValue, ExpenseCategory expected)
    {
        var (expense, error) = await _sut.CreateAsync(Request(category: apiValue), OwnerId, Owner);

        Assert.Null(error);
        Assert.Equal(expected.ToApiValue(), expense!.Category);
    }

    [Fact]
    public async Task CreateAsync_TrimsDescription()
    {
        var (expense, _) = await _sut.CreateAsync(Request(description: "  Tutup galon  "), OwnerId, Owner);

        Assert.Equal("Tutup galon", expense!.Description);
    }

    [Theory]
    [InlineData("", "Kategori pengeluaran wajib dipilih.")]
    [InlineData("   ", "Kategori pengeluaran wajib dipilih.")]
    [InlineData("nope", "Kategori pengeluaran tidak valid.")]
    public async Task CreateAsync_InvalidCategory_ReturnsError(string category, string expectedError)
    {
        var (expense, error) = await _sut.CreateAsync(Request(category: category), OwnerId, Owner);

        Assert.Null(expense);
        Assert.Equal(expectedError, error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyDescription_ReturnsError(string description)
    {
        var (expense, error) = await _sut.CreateAsync(Request(description: description), OwnerId, Owner);

        Assert.Null(expense);
        Assert.Equal("Deskripsi pengeluaran wajib diisi.", error);
    }

    [Fact]
    public async Task CreateAsync_DescriptionTooLong_ReturnsError()
    {
        var (expense, error) = await _sut.CreateAsync(Request(description: new string('a', 256)), OwnerId, Owner);

        Assert.Null(expense);
        Assert.Equal("Deskripsi pengeluaran tidak boleh lebih dari 255 karakter.", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public async Task CreateAsync_NonPositiveAmount_ReturnsError(decimal amount)
    {
        var (expense, error) = await _sut.CreateAsync(Request(amount: amount), OwnerId, Owner);

        Assert.Null(expense);
        Assert.Equal("Jumlah pengeluaran harus berupa angka positif.", error);
    }

    [Fact]
    public async Task CreateAsync_FutureExpenseDate_ReturnsError()
    {
        var (expense, error) = await _sut.CreateAsync(Request(expenseDate: Today.AddDays(1)), OwnerId, Owner);

        Assert.Null(expense);
        Assert.Equal("Tanggal pengeluaran tidak boleh di masa depan.", error);
    }

    // ── Get ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyExpensesOnGivenBusinessDate()
    {
        await _sut.CreateAsync(Request(), OwnerId, Owner);
        await _sut.CreateAsync(
            Request(description: "Iuran sampah", category: "dues", expenseDate: Today.AddDays(-1)), OwnerId, Owner);

        var result = (await _sut.GetAllAsync(Today, OwnerId, Owner)).ToList();

        Assert.Single(result);
        Assert.Equal("Isi bensin truk", result[0].Description);
    }

    [Fact]
    public async Task GetAllAsync_NoDate_DefaultsToTodayWib()
    {
        await _sut.CreateAsync(Request(), OwnerId, Owner);

        var result = await _sut.GetAllAsync(null, OwnerId, Owner);

        Assert.Single(result);
    }

    // ── Update ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesFields()
    {
        var (created, _) = await _sut.CreateAsync(Request(), OwnerId, Owner);

        var (updated, notFound, error) = await _sut.UpdateAsync(created!.Id,
            new UpdateExpenseRequest("salary", "Gaji karyawan mingguan", 250000m, Today.AddDays(-1)), OwnerId, Owner);

        Assert.False(notFound);
        Assert.Null(error);
        Assert.Equal("salary", updated!.Category);
        Assert.Equal("Gaji karyawan mingguan", updated.Description);
        Assert.Equal(250000m, updated.Amount);
        Assert.Equal(Today.AddDays(-1), updated.ExpenseDate);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNotFound()
    {
        var (updated, notFound, error) = await _sut.UpdateAsync(
            Guid.NewGuid(), new UpdateExpenseRequest("fuel", "Isi bensin", 1m, Today), OwnerId, Owner);

        Assert.Null(updated);
        Assert.True(notFound);
        Assert.Equal("Pengeluaran tidak ditemukan.", error);
    }

    [Fact]
    public async Task UpdateAsync_InvalidPayload_ReturnsValidationError()
    {
        var (created, _) = await _sut.CreateAsync(Request(), OwnerId, Owner);

        var (updated, notFound, error) = await _sut.UpdateAsync(
            created!.Id, new UpdateExpenseRequest("fuel", "  ", 0m, Today), OwnerId, Owner);

        Assert.Null(updated);
        Assert.False(notFound);
        Assert.Equal("Deskripsi pengeluaran wajib diisi.", error);
    }

    // ── Delete ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingExpense_RemovesRow()
    {
        var (created, _) = await _sut.CreateAsync(Request(), OwnerId, Owner);

        var (success, notFound, error) = await _sut.DeleteAsync(created!.Id, OwnerId, Owner);

        Assert.True(success);
        Assert.False(notFound);
        Assert.Null(error);
        Assert.Empty(_db.Expenses);
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsNotFound()
    {
        var (success, notFound, error) = await _sut.DeleteAsync(Guid.NewGuid(), OwnerId, Owner);

        Assert.False(success);
        Assert.True(notFound);
        Assert.Equal("Pengeluaran tidak ditemukan.", error);
    }

    // ── Kurir/kasir (FR-STL-014) ───────────────────────────────────────────

    [Theory]
    [InlineData("fuel")]
    [InlineData("gallon_cap")]
    [InlineData("cleaning")]
    [InlineData("other")]
    public async Task CreateAsync_Staff_AllowedCategoryToday_CreatesAndOpensTheDay(string category)
    {
        var (expense, error) = await _sut.CreateAsync(Request(category: category), KurirId, Kurir);

        Assert.Null(error);
        Assert.Equal("Andi", expense!.CreatedByName);
        Assert.Contains(_db.DailySettlements, s => s.UserId == KurirId && s.BusinessDate == Today);
    }

    [Theory]
    [InlineData("dues")]
    [InlineData("electricity")]
    [InlineData("salary")]
    public async Task CreateAsync_Staff_OwnerOnlyCategory_ReturnsError(string category)
    {
        var (expense, error) = await _sut.CreateAsync(Request(category: category), KurirId, Kurir);

        Assert.Null(expense);
        Assert.Equal("Kategori pengeluaran ini hanya dapat dicatat oleh owner.", error);
        Assert.Empty(_db.Expenses);
    }

    [Fact]
    public async Task CreateAsync_Staff_PastDateWithoutSettlementRow_ReturnsError()
    {
        var (expense, error) = await _sut.CreateAsync(Request(expenseDate: Today.AddDays(-1)), KurirId, Kurir);

        Assert.Null(expense);
        Assert.Equal(
            "Pengeluaran hanya dapat dicatat untuk hari ini atau hari kerja yang settlement-nya belum disetujui.",
            error);
        Assert.Empty(_db.DailySettlements);
    }

    [Fact]
    public async Task CreateAsync_Staff_PendingEarlierDay_IsARepairAndSkipsGateA()
    {
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Rejected);

        var (expense, error) = await EnforcingSut().CreateAsync(
            Request(expenseDate: Today.AddDays(-1)), KurirId, Kurir);

        Assert.Null(error);
        Assert.Equal(Today.AddDays(-1), expense!.ExpenseDate);
    }

    [Fact]
    public async Task CreateAsync_Staff_TodayWhileEarlierDayPending_IsBlockedByGateA()
    {
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Open);

        var (expense, error) = await EnforcingSut().CreateAsync(Request(), KurirId, Kurir);

        Assert.Null(expense);
        Assert.StartsWith("Selesaikan settlement", error);
        Assert.Empty(_db.Expenses);
    }

    [Fact]
    public async Task CreateAsync_Staff_ApprovedDay_IsBlockedByGateB()
    {
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Approved);

        var (expense, error) = await _sut.CreateAsync(Request(expenseDate: Today.AddDays(-1)), KurirId, Kurir);

        Assert.Null(expense);
        Assert.Contains("sudah settlement", error);
    }

    [Fact]
    public async Task CreateAsync_Owner_IsNotLimitedToStaffCategoriesOrDates()
    {
        var (expense, error) = await EnforcingSut().CreateAsync(
            Request(category: "salary", expenseDate: Today.AddDays(-3)), OwnerId, Owner);

        Assert.Null(error);
        Assert.Equal("salary", expense!.Category);
    }

    [Fact]
    public async Task GetAllAsync_Staff_SeesOnlyOwnExpenses_EvenWhenAskingForAnotherUser()
    {
        AddExpense(OwnerId, Today, "Owner");
        AddExpense(KurirId, Today, "Andi");
        AddExpense(OtherKurirId, Today, "Rudi");

        var own = (await _sut.GetAllAsync(Today, KurirId, Kurir, userId: OtherKurirId)).ToList();

        Assert.Single(own);
        Assert.Equal("Andi", own[0].Description);
    }

    [Fact]
    public async Task GetAllAsync_Owner_SeesEveryone_OrOneUserWithFilter()
    {
        AddExpense(OwnerId, Today, "Owner");
        AddExpense(KurirId, Today, "Andi");
        AddExpense(OtherKurirId, Today, "Rudi");

        var all = await _sut.GetAllAsync(Today, OwnerId, Owner);
        var kurirOnly = (await _sut.GetAllAsync(Today, OwnerId, Owner, userId: KurirId)).ToList();

        Assert.Equal(3, all.Count());
        Assert.Single(kurirOnly);
        Assert.Equal("Andi", kurirOnly[0].Description);
    }

    [Fact]
    public async Task UpdateAsync_Staff_AnotherUsersExpense_ReturnsError()
    {
        var other = AddExpense(OtherKurirId, Today);

        var (updated, notFound, error) = await _sut.UpdateAsync(
            other.Id, new UpdateExpenseRequest("fuel", "Diubah", 1000m, Today), KurirId, Kurir);

        Assert.Null(updated);
        Assert.False(notFound);
        Assert.Equal("Anda hanya dapat mengubah atau menghapus pengeluaran Anda sendiri.", error);
        Assert.Equal("Isi bensin", _db.Expenses.Single().Description);
    }

    [Fact]
    public async Task UpdateAsync_Staff_OwnerOnlyCategory_ReturnsError()
    {
        var own = AddExpense(KurirId, Today);

        var (updated, _, error) = await _sut.UpdateAsync(
            own.Id, new UpdateExpenseRequest("salary", "Gaji", 1000m, Today), KurirId, Kurir);

        Assert.Null(updated);
        Assert.Equal("Kategori pengeluaran ini hanya dapat dicatat oleh owner.", error);
    }

    [Fact]
    public async Task UpdateAsync_Staff_InPlaceFixWhileBlocked_IsAllowed()
    {
        // Recorded before yesterday's settlement was rejected; fixing it is a correction, not new work.
        var own = AddExpense(KurirId, Today);
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Rejected);

        var (updated, _, error) = await EnforcingSut().UpdateAsync(
            own.Id, new UpdateExpenseRequest("fuel", "Isi bensin", 65000m, Today), KurirId, Kurir);

        Assert.Null(error);
        Assert.Equal(65000m, updated!.Amount);
    }

    [Fact]
    public async Task UpdateAsync_Staff_MovingToADayWithoutSettlementRow_ReturnsError()
    {
        var own = AddExpense(KurirId, Today);

        var (updated, _, error) = await _sut.UpdateAsync(
            own.Id, new UpdateExpenseRequest("fuel", "Isi bensin", 50000m, Today.AddDays(-2)), KurirId, Kurir);

        Assert.Null(updated);
        Assert.Equal(
            "Pengeluaran hanya dapat dicatat untuk hari ini atau hari kerja yang settlement-nya belum disetujui.",
            error);
    }

    [Fact]
    public async Task UpdateAsync_MovingToAnotherDay_OpensThatDaysSettlementRow()
    {
        var own = AddExpense(KurirId, Today.AddDays(-1));

        var (updated, _, error) = await _sut.UpdateAsync(
            own.Id, new UpdateExpenseRequest("fuel", "Isi bensin", 50000m, Today), OwnerId, Owner);

        Assert.Null(error);
        Assert.Equal(Today, updated!.ExpenseDate);
        Assert.Contains(_db.DailySettlements, s => s.UserId == KurirId && s.BusinessDate == Today);
    }

    [Fact]
    public async Task DeleteAsync_Staff_AnotherUsersExpense_ReturnsErrorAndKeepsRow()
    {
        var other = AddExpense(OtherKurirId, Today);

        var (success, notFound, error) = await _sut.DeleteAsync(other.Id, KurirId, Kurir);

        Assert.False(success);
        Assert.False(notFound);
        Assert.Equal("Anda hanya dapat mengubah atau menghapus pengeluaran Anda sendiri.", error);
        Assert.Single(_db.Expenses);
    }

    [Fact]
    public async Task DeleteAsync_Staff_OwnExpenseOnApprovedDay_IsBlockedByGateB()
    {
        var own = AddExpense(KurirId, Today.AddDays(-1));
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Approved);

        var (success, _, error) = await _sut.DeleteAsync(own.Id, KurirId, Kurir);

        Assert.False(success);
        Assert.Contains("sudah settlement", error);
        Assert.Single(_db.Expenses);
    }

    [Fact]
    public async Task DeleteAsync_Owner_CanDeleteAStaffExpense()
    {
        var staffExpense = AddExpense(KurirId, Today);

        var (success, _, error) = await _sut.DeleteAsync(staffExpense.Id, OwnerId, Owner);

        Assert.True(success);
        Assert.Null(error);
        Assert.Empty(_db.Expenses);
    }
}
