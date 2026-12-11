using Pos.Api.Data;
using Pos.Api.Data.Enums;
using Pos.Api.DTOs.ContainerLoans;
using Pos.Api.DTOs.ContainerReturns;
using Pos.Api.DTOs.Transactions;
using Pos.Api.Models;
using Pos.Api.Services;
using Pos.Api.Services.Implementations;
using Pos.Test.Helpers;

namespace Pos.Test.Services;

/// <summary>FR-CON-008 — empty containers returned without a sale.</summary>
public class ContainerLoanServiceTests
{
    private readonly AppDbContext _db;
    private readonly ContainerLoanService _sut;

    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid KurirId = Guid.NewGuid();
    private static readonly Guid OtherKurirId = Guid.NewGuid();
    private static readonly Guid KasirId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ConfidentialCustomerId = Guid.NewGuid();
    private static readonly Guid InactiveCustomerId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid InactiveWarehouseId = Guid.NewGuid();
    private static readonly Guid VehicleId = Guid.NewGuid();
    private static readonly Guid OtherVehicleId = Guid.NewGuid();
    private static readonly Guid GasId = Guid.NewGuid();
    private static readonly Guid GalonId = Guid.NewGuid();
    private static readonly Guid SimpleId = Guid.NewGuid();
    private static readonly Guid InactiveRefillableId = Guid.NewGuid();

    public ContainerLoanServiceTests()
    {
        _db = DbContextFactory.Create(Guid.NewGuid().ToString());
        _sut = new ContainerLoanService(_db, DbContextFactory.CreateGuard(_db));
        Seed();
    }

    private void Seed()
    {
        _db.Users.AddRange(
            new User { Id = OwnerId, Name = "Owner", Username = "owner", PasswordHash = "x", Role = UserRole.Owner, IsActive = true },
            new User { Id = KurirId, Name = "Andi", Username = "andi", PasswordHash = "x", Role = UserRole.Kurir, IsActive = true },
            new User { Id = OtherKurirId, Name = "Rudi", Username = "rudi", PasswordHash = "x", Role = UserRole.Kurir, IsActive = true },
            new User { Id = KasirId, Name = "Sari", Username = "sari", PasswordHash = "x", Role = UserRole.Kasir, IsActive = true }
        );
        _db.Customers.AddRange(
            new Customer { Id = CustomerId, Name = "Pak Budi", IsActive = true },
            new Customer { Id = ConfidentialCustomerId, Name = "Rahasia", IsActive = true, IsConfidential = true },
            new Customer { Id = InactiveCustomerId, Name = "Toko Tutup", IsActive = false }
        );
        _db.Locations.AddRange(
            new Location { Id = WarehouseId, Name = "Gudang", Type = LocationType.Warehouse, IsActive = true },
            new Location { Id = InactiveWarehouseId, Name = "Gudang Lama", Type = LocationType.Warehouse, IsActive = false },
            new Location { Id = VehicleId, Name = "Motor Andi", Type = LocationType.Vehicle, AssignedTo = KurirId, IsActive = true },
            new Location { Id = OtherVehicleId, Name = "Motor Rudi", Type = LocationType.Vehicle, AssignedTo = OtherKurirId, IsActive = true }
        );
        _db.Products.AddRange(
            new Product
            {
                Id = GasId, Name = "Gas LPG 3 kg", Category = ProductCategory.Refillable,
                ProductionType = ProductionType.Purchased, Type = ProductType.Gas,
                Unit = "tabung", BasePrice = 20000, IsActive = true
            },
            new Product
            {
                Id = GalonId, Name = "Galon", Category = ProductCategory.Refillable,
                ProductionType = ProductionType.SelfProduced, Type = ProductType.Air,
                Unit = "galon", BasePrice = 5000, IsActive = true
            },
            new Product
            {
                Id = SimpleId, Name = "Air Kemasan", Category = ProductCategory.Simple,
                Type = ProductType.Air, Unit = "karton", BasePrice = 25000, IsActive = true
            },
            new Product
            {
                Id = InactiveRefillableId, Name = "Gas Lama", Category = ProductCategory.Refillable,
                ProductionType = ProductionType.Purchased, Type = ProductType.Gas,
                Unit = "tabung", BasePrice = 18000, IsActive = false
            }
        );
        _db.SaveChanges();
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static CreateContainerReturnRequest Request(
        Guid customerId, Guid locationId, string? note, params (Guid ProductId, int Quantity)[] items) =>
        new(customerId, locationId,
            items.Select(i => new ContainerReturnItemRequest(i.ProductId, i.Quantity)).ToList(), note);

    /// <summary>Kurir Andi records a return for Pak Budi into his own vehicle.</summary>
    private Task<(ContainerReturnResponse? Return, string? Error)> KurirReturnAsync(
        params (Guid ProductId, int Quantity)[] items) =>
        _sut.CreateReturnAsync(Request(CustomerId, VehicleId, null, items), KurirId, "kurir");

    private void AssertNothingWritten()
    {
        Assert.Empty(_db.ContainerLoans);
        Assert.Empty(_db.StockMovements);
    }

    // ── Create: ledger shape ───────────────────────────────────────────────

    [Fact]
    public async Task CreateReturn_KurirOwnVehicle_WritesNegativeLoanAndLinkedEmptyReceive()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, VehicleId, "Titip tabung", (GasId, 3)), KurirId, "kurir");

        Assert.Null(error);
        Assert.NotNull(result);

        var loan = Assert.Single(_db.ContainerLoans.ToList());
        Assert.Equal(-3, loan.Quantity);
        Assert.Null(loan.TransactionId);
        Assert.Equal(CustomerId, loan.CustomerId);
        Assert.Equal(KurirId, loan.CreatedBy);
        Assert.Equal("Titip tabung", loan.Note);
        Assert.False(loan.IsReversed);

        var movement = Assert.Single(_db.StockMovements.ToList());
        Assert.Equal(MovementType.Receive, movement.MovementType);
        Assert.Equal(ContainerStatus.Empty, movement.ContainerStatus);
        Assert.Equal(3, movement.Quantity);
        Assert.Equal(VehicleId, movement.ToLocationId);
        Assert.Null(movement.FromLocationId);
        Assert.Null(movement.TransactionId);
        Assert.Equal(loan.Id, movement.ContainerLoanId);
        Assert.NotNull(movement.BatchId);
        Assert.Equal(KurirId, movement.CreatedBy);
    }

    [Fact]
    public async Task CreateReturn_MultipleItems_ShareOneBatchAndAreReturnedTogether()
    {
        var (result, _) = await KurirReturnAsync((GasId, 2), (GalonId, 1));

        var movements = _db.StockMovements.ToList();
        Assert.Equal(2, movements.Count);
        var batchId = Assert.Single(movements.Select(m => m.BatchId).Distinct());
        Assert.Equal(batchId, result!.BatchId);

        Assert.Equal("Pak Budi", result.CustomerName);
        Assert.Equal("Motor Andi", result.LocationName);
        Assert.Equal(KurirId, result.StaffId);
        Assert.Equal("Andi", result.StaffName);
        Assert.False(result.IsReversed);
        Assert.Equal(new[] { "Galon", "Gas LPG 3 kg" }, result.Items.Select(i => i.ProductName));
        Assert.Equal(new[] { 1, 2 }, result.Items.Select(i => i.Quantity));
        Assert.All(result.Items, i => Assert.Contains(movements, m => m.Id == i.MovementId && m.ContainerLoanId == i.ContainerLoanId));
    }

    [Fact]
    public async Task CreateReturn_IsNotATransaction()
    {
        await KurirReturnAsync((GasId, 2));

        Assert.Empty(_db.Transactions);
        Assert.Empty(_db.Payments);
    }

    [Fact]
    public async Task CreateReturn_BlankNote_StoresNullNoteAndDefaultMovementNote()
    {
        await _sut.CreateReturnAsync(Request(CustomerId, VehicleId, "   ", (GasId, 1)), KurirId, "kurir");

        Assert.Null(_db.ContainerLoans.Single().Note);
        Assert.Equal("Pengembalian/Peminjaman kontainer kosong", _db.StockMovements.Single().Note);
    }

    // ── Create: location locks per role ────────────────────────────────────

    [Fact]
    public async Task CreateReturn_KurirOtherKurirsVehicle_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, OtherVehicleId, null, (GasId, 1)), KurirId, "kurir");

        Assert.Null(result);
        Assert.Equal("Lokasi tidak valid untuk peran Anda.", error);
        AssertNothingWritten();
    }

    [Fact]
    public async Task CreateReturn_KurirWarehouse_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, WarehouseId, null, (GasId, 1)), KurirId, "kurir");

        Assert.Null(result);
        Assert.Equal("Lokasi tidak valid untuk peran Anda.", error);
    }

    [Fact]
    public async Task CreateReturn_KasirWarehouse_Succeeds()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, WarehouseId, null, (GasId, 1)), KasirId, "kasir");

        Assert.Null(error);
        Assert.Equal(WarehouseId, result!.LocationId);
    }

    [Fact]
    public async Task CreateReturn_KasirVehicle_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, VehicleId, null, (GasId, 1)), KasirId, "kasir");

        Assert.Null(result);
        Assert.Equal("Lokasi tidak valid untuk peran Anda.", error);
    }

    [Fact]
    public async Task CreateReturn_OwnerAnyActiveLocation_Succeeds()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, OtherVehicleId, null, (GasId, 1)), OwnerId, "owner");

        Assert.Null(error);
        Assert.Equal(OtherVehicleId, result!.LocationId);
    }

    [Fact]
    public async Task CreateReturn_InactiveLocation_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, InactiveWarehouseId, null, (GasId, 1)), OwnerId, "owner");

        Assert.Null(result);
        Assert.Equal("Lokasi tidak valid.", error);
    }

    // ── Create: products, customer, items, note ────────────────────────────

    [Fact]
    public async Task CreateReturn_SimpleProduct_ReturnsError()
    {
        var (result, error) = await KurirReturnAsync((GasId, 1), (SimpleId, 1));

        Assert.Null(result);
        Assert.Equal("Kontainer kosong hanya berlaku untuk produk refillable yang aktif.", error);
        AssertNothingWritten();
    }

    [Fact]
    public async Task CreateReturn_InactiveRefillableProduct_ReturnsError()
    {
        var (result, error) = await KurirReturnAsync((InactiveRefillableId, 1));

        Assert.Null(result);
        Assert.Equal("Kontainer kosong hanya berlaku untuk produk refillable yang aktif.", error);
    }

    [Fact]
    public async Task CreateReturn_UnknownProduct_ReturnsError()
    {
        var (result, error) = await KurirReturnAsync((Guid.NewGuid(), 1));

        Assert.Null(result);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task CreateReturn_InactiveCustomer_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(InactiveCustomerId, VehicleId, null, (GasId, 1)), KurirId, "kurir");

        Assert.Null(result);
        Assert.Equal("Pelanggan tidak valid.", error);
    }

    [Fact]
    public async Task CreateReturn_ConfidentialCustomer_RejectedForKurir_AllowedForOwner()
    {
        var (kurirResult, kurirError) = await _sut.CreateReturnAsync(
            Request(ConfidentialCustomerId, VehicleId, null, (GasId, 1)), KurirId, "kurir");
        var (ownerResult, ownerError) = await _sut.CreateReturnAsync(
            Request(ConfidentialCustomerId, WarehouseId, null, (GasId, 1)), OwnerId, "owner");

        Assert.Null(kurirResult);
        Assert.Equal("Pelanggan tidak valid.", kurirError);
        Assert.Null(ownerError);
        Assert.NotNull(ownerResult);
    }

    [Fact]
    public async Task CreateReturn_NoItems_ReturnsError()
    {
        var (result, error) = await KurirReturnAsync();

        Assert.Null(result);
        Assert.Equal("Tambahkan minimal satu kontainer kosong.", error);
    }

    [Fact]
    public async Task CreateReturn_NullItems_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            new CreateContainerReturnRequest(CustomerId, VehicleId, null, null), KurirId, "kurir");

        Assert.Null(result);
        Assert.Equal("Tambahkan minimal satu kontainer kosong.", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task CreateReturn_QuantityBelowOne_ReturnsError(int quantity)
    {
        var (result, error) = await KurirReturnAsync((GasId, quantity));

        Assert.Null(result);
        Assert.Equal("Jumlah kontainer minimal 1.", error);
        AssertNothingWritten();
    }

    [Fact]
    public async Task CreateReturn_DuplicateProducts_ReturnsError()
    {
        var (result, error) = await KurirReturnAsync((GasId, 1), (GasId, 2));

        Assert.Null(result);
        Assert.Equal("Produk tidak boleh duplikat.", error);
    }

    [Fact]
    public async Task CreateReturn_NoteLongerThan255_ReturnsError()
    {
        var (result, error) = await _sut.CreateReturnAsync(
            Request(CustomerId, VehicleId, new string('x', 256), (GasId, 1)), KurirId, "kurir");

        Assert.Null(result);
        Assert.Equal("Catatan tidak boleh lebih dari 255 karakter.", error);
    }

    // ── Effects on stock and on the customer's balance ─────────────────────

    [Fact]
    public async Task CreateReturn_AddsEmptyStockAtTheLocation()
    {
        await KurirReturnAsync((GasId, 4));

        var levels = await new StockService(_db, DbContextFactory.CreateGuard(_db)).GetLevelsAsync(VehicleId);
        var gas = levels.Single(l => l.ProductId == GasId);

        Assert.Equal(4, gas.QuantityEmpty);
        Assert.Equal(0, gas.QuantityFilled);
    }

    [Fact]
    public async Task CreateReturn_ReducesTheCustomersNetBalance()
    {
        _db.ContainerLoans.Add(new ContainerLoan
        {
            CustomerId = CustomerId, ProductId = GasId, Quantity = 5, CreatedBy = KurirId
        });
        _db.SaveChanges();

        await KurirReturnAsync((GasId, 2));

        var balance = await new CustomerService(_db).GetContainerLoansAsync(CustomerId, "kurir");
        Assert.Equal(3, Assert.Single(balance!.Items).NetQuantity);
    }

    [Fact]
    public async Task CancelReturn_ReversingAnyMovement_RevertsTheWholeReturn()
    {
        var (created, _) = await KurirReturnAsync((GasId, 2), (GalonId, 1));
        var stock = new StockService(_db, DbContextFactory.CreateGuard(_db));

        var (reversals, error) = await stock.ReverseMovementAsync(created!.Items.First().MovementId, OwnerId);

        Assert.Null(error);
        Assert.Equal(2, reversals!.Count());
        Assert.All(_db.ContainerLoans.ToList(), loan => Assert.True(loan.IsReversed));

        var levels = await stock.GetLevelsAsync(VehicleId);
        Assert.All(levels.Where(l => l.ProductId == GasId || l.ProductId == GalonId),
            l => Assert.Equal(0, l.QuantityEmpty));

        var balance = await new CustomerService(_db).GetContainerLoansAsync(CustomerId, "owner");
        Assert.Empty(balance!.Items);

        var listed = Assert.Single(await _sut.GetReturnsAsync(OwnerId, "owner", null));
        Assert.True(listed.IsReversed);
        Assert.Equal(2, listed.Items.Count());
    }

    // ── List ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetReturns_KurirSeesOnlyOwn_OwnerSeesAll()
    {
        await KurirReturnAsync((GasId, 1));
        await _sut.CreateReturnAsync(Request(CustomerId, OtherVehicleId, null, (GasId, 2)), OtherKurirId, "kurir");

        var kurirList = (await _sut.GetReturnsAsync(KurirId, "kurir", null)).ToList();
        var ownerList = (await _sut.GetReturnsAsync(OwnerId, "owner", null)).ToList();

        Assert.Equal(KurirId, Assert.Single(kurirList).StaffId);
        Assert.Equal(2, ownerList.Count);
    }

    [Fact]
    public async Task GetReturns_ExcludesInSaleReturnsAndOwnerManualLoans()
    {
        // Empties taken back during a sale belong to the transaction (FR-CON-002)
        await new TransactionService(_db, DbContextFactory.CreateGuard(_db)).CreateAsync(
            new CreateTransactionRequest("delivery", CustomerId, VehicleId,
                new[] { new TransactionItemRequest(GasId, 1, 20000m) },
                20000m, "cash", null, new[] { new ContainerReturnRequest(GasId, 1) }, null),
            KurirId, "kurir");

        // Owner manual "Terima dari Pelanggan" is an adjustment (FR-CON-006)
        await _sut.CreateBulkAsync(
            new BulkCreateContainerLoanRequest(CustomerId, WarehouseId,
                new[] { new BulkContainerLoanItem(GasId, -2, "empty", null) }, null),
            OwnerId);

        await KurirReturnAsync((GalonId, 3));

        var only = Assert.Single(await _sut.GetReturnsAsync(OwnerId, "owner", null));
        Assert.Equal(GalonId, Assert.Single(only.Items).ProductId);
    }

    [Fact]
    public async Task GetReturns_FiltersByWibDay()
    {
        await KurirReturnAsync((GasId, 1));

        Assert.Single(await _sut.GetReturnsAsync(OwnerId, "owner", WibTimeZone.TodayWib()));
        Assert.Empty(await _sut.GetReturnsAsync(OwnerId, "owner", WibTimeZone.TodayWib().AddDays(-1)));
    }

    // ── Settlement gates (FR-STL-002) ──────────────────────────────────────

    private static readonly DateOnly Today = WibTimeZone.TodayWib();

    /// <summary>A service whose guard enforces settlement from 30 days ago, so pending days count.</summary>
    private ContainerLoanService EnforcedSut() =>
        new(_db, DbContextFactory.CreateGuard(_db, Today.AddDays(-30)));

    private void AddSettlement(Guid userId, DateOnly date, SettlementStatus status)
    {
        _db.DailySettlements.Add(new DailySettlement
        {
            Id = Guid.NewGuid(), UserId = userId, BusinessDate = date, Status = status
        });
        _db.SaveChanges();
    }

    private void AssertNoContainerWrites()
    {
        Assert.Empty(_db.ContainerLoans);
        Assert.Empty(_db.StockMovements);
    }

    [Fact]
    public async Task CreateReturn_KurirWithPendingEarlierDay_IsBlocked()
    {
        AddSettlement(KurirId, Today.AddDays(-1), SettlementStatus.Open);

        var (result, error) = await EnforcedSut().CreateReturnAsync(
            Request(CustomerId, VehicleId, null, (GasId, 2)), KurirId, "kurir");

        Assert.Null(result);
        Assert.NotNull(error);
        AssertNoContainerWrites();
    }

    [Fact]
    public async Task CreateReturn_TodayAlreadyApproved_IsBlocked()
    {
        AddSettlement(KasirId, Today, SettlementStatus.Approved);

        var (result, error) = await EnforcedSut().CreateReturnAsync(
            Request(CustomerId, WarehouseId, null, (GalonId, 1)), KasirId, "kasir");

        Assert.Null(result);
        Assert.NotNull(error);
        AssertNoContainerWrites();
    }

    [Fact]
    public async Task CreateReturn_OpenDay_OpensTodaysSettlementRow()
    {
        var (result, error) = await EnforcedSut().CreateReturnAsync(
            Request(CustomerId, VehicleId, null, (GasId, 1)), KurirId, "kurir");

        Assert.Null(error);
        Assert.NotNull(result);
        var row = Assert.Single(_db.DailySettlements.ToList());
        Assert.Equal(KurirId, row.UserId);
        Assert.Equal(Today, row.BusinessDate);
    }

    [Fact]
    public async Task CreateBulk_KasirWithPendingEarlierDay_IsBlocked()
    {
        AddSettlement(KasirId, Today.AddDays(-2), SettlementStatus.Submitted);

        var (loans, error) = await EnforcedSut().CreateBulkAsync(
            new BulkCreateContainerLoanRequest(CustomerId, WarehouseId,
                new[] { new BulkContainerLoanItem(GasId, 2, "filled", null) }, null),
            KasirId);

        Assert.Null(loans);
        Assert.NotNull(error);
        AssertNoContainerWrites();
    }

    [Fact]
    public async Task CreateBulk_OwnerIsNotBlockedByAPendingDay()
    {
        AddSettlement(OwnerId, Today.AddDays(-1), SettlementStatus.Open);

        var (loans, error) = await EnforcedSut().CreateBulkAsync(
            new BulkCreateContainerLoanRequest(CustomerId, WarehouseId,
                new[] { new BulkContainerLoanItem(GasId, 2, "filled", null) }, null),
            OwnerId);

        Assert.Null(error);
        Assert.Single(loans!);
    }
}
