using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.UnitTests.Common;

public sealed class BatchInventoryRulesTests
{
    [Fact]
    public void ValidateQuantities_AllowsValidValues()
    {
        var act = () => BatchInventoryRules.ValidateQuantities(100, 80);
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(10, -1)]
    [InlineData(5, 10)]
    public void ValidateQuantities_ThrowsForInvalidValues(int quantity, int remaining)
    {
        var act = () => BatchInventoryRules.ValidateQuantities(quantity, remaining);
        act.Should().Throw<BadRequestAppException>();
    }

    [Fact]
    public void EnsureCanBeSold_ThrowsForExpiredBatch()
    {
        var batch = new MedicineBatch
        {
            BatchNumber = "EXP",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            RemainingQuantity = 10,
            Quantity = 10,
            IsActive = true
        };

        var act = () => BatchInventoryRules.EnsureCanBeSold(batch, 1);
        act.Should().Throw<BadRequestAppException>().WithMessage("*expired*");
    }

    [Fact]
    public void EnsureCanBeSold_ThrowsForInsufficientStock()
    {
        var batch = new MedicineBatch
        {
            BatchNumber = "LOW",
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(6)),
            RemainingQuantity = 2,
            Quantity = 10,
            IsActive = true
        };

        var act = () => BatchInventoryRules.EnsureCanBeSold(batch, 5);
        act.Should().Throw<BadRequestAppException>().WithMessage("*Insufficient stock*");
    }

    [Fact]
    public void GetSellableQuantity_ExcludesExpiredAndInactiveBatches()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var batches = new[]
        {
            new MedicineBatch
            {
                BatchNumber = "VALID",
                ExpiryDate = today.AddMonths(6),
                RemainingQuantity = 10,
                IsActive = true
            },
            new MedicineBatch
            {
                BatchNumber = "EXPIRED",
                ExpiryDate = today.AddDays(-1),
                RemainingQuantity = 5,
                IsActive = true
            },
            new MedicineBatch
            {
                BatchNumber = "INACTIVE",
                ExpiryDate = today.AddYears(1),
                RemainingQuantity = 3,
                IsActive = false
            }
        };

        BatchInventoryRules.GetSellableQuantity(batches, today).Should().Be(10);
        BatchInventoryRules.GetExpiredRemainingQuantity(batches, today).Should().Be(5);
    }

    [Fact]
    public void ValidateFutureExpiryDate_RejectsPastOrToday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var act = () => BatchInventoryRules.ValidateFutureExpiryDate(today);
        act.Should().Throw<BadRequestAppException>();

        var pastAct = () => BatchInventoryRules.ValidateFutureExpiryDate(today.AddDays(-1));
        pastAct.Should().Throw<BadRequestAppException>();
    }
}
