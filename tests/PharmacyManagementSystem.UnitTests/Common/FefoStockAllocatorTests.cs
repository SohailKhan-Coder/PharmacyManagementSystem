using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.UnitTests.Common;

public sealed class FefoStockAllocatorTests
{
    private readonly Guid _medicineId = Guid.NewGuid();
    private const string MedicineName = "Test Medicine";

    [Fact]
    public void Allocate_UsesEarliestExpiryBatchFirst()
    {
        var today = new DateOnly(2026, 8, 12);
        var earlyBatch = CreateBatch("EARLY", today.AddMonths(6), 30, 10m, createdAt: DateTime.UtcNow.AddDays(-2));
        var lateBatch = CreateBatch("LATE", today.AddYears(2), 100, 9m, createdAt: DateTime.UtcNow.AddDays(-1));

        var allocations = FefoStockAllocator.Allocate(
            [lateBatch, earlyBatch],
            _medicineId,
            MedicineName,
            50,
            today);

        allocations.Should().HaveCount(2);
        allocations[0].Batch.BatchNumber.Should().Be("EARLY");
        allocations[0].Quantity.Should().Be(30);
        allocations[1].Batch.BatchNumber.Should().Be("LATE");
        allocations[1].Quantity.Should().Be(20);
    }

    [Fact]
    public void Allocate_SkipsExpiredBatches()
    {
        var today = new DateOnly(2026, 8, 12);
        var expiredBatch = CreateBatch("EXPIRED", today.AddDays(-1), 50, 5m);
        var validBatch = CreateBatch("VALID", today.AddMonths(6), 10, 8m);

        var allocations = FefoStockAllocator.Allocate(
            [expiredBatch, validBatch],
            _medicineId,
            MedicineName,
            5,
            today);

        allocations.Should().ContainSingle();
        allocations[0].Batch.BatchNumber.Should().Be("VALID");
    }

    [Fact]
    public void Allocate_ThrowsWhenInsufficientStock()
    {
        var today = new DateOnly(2026, 8, 12);
        var batch = CreateBatch("B1", today.AddMonths(6), 5, 10m);

        var act = () => FefoStockAllocator.Allocate([batch], _medicineId, MedicineName, 10, today);

        act.Should().Throw<BadRequestAppException>()
            .WithMessage("*Insufficient non-expired stock*");
    }

    [Fact]
    public void Allocate_ThrowsWhenQuantityIsZero()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var batch = CreateBatch("B1", today.AddMonths(6), 5, 10m);

        var act = () => FefoStockAllocator.Allocate([batch], _medicineId, MedicineName, 0, today);

        act.Should().Throw<BadRequestAppException>()
            .WithMessage("*greater than zero*");
    }

    private MedicineBatch CreateBatch(
        string batchNumber,
        DateOnly expiryDate,
        int remainingQuantity,
        decimal salePrice,
        DateTime? createdAt = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            MedicineId = _medicineId,
            BatchNumber = batchNumber,
            ExpiryDate = expiryDate,
            Quantity = remainingQuantity,
            RemainingQuantity = remainingQuantity,
            SalePrice = salePrice,
            PurchasePrice = salePrice / 2,
            IsActive = true,
            IsDeleted = false,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
}
