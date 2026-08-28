using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.UnitTests.Domain;

public sealed class MedicineBatchTests
{
    [Fact]
    public void IsExpired_ReturnsTrueForPastExpiryDate()
    {
        var batch = new MedicineBatch
        {
            ExpiryDate = new DateOnly(2020, 1, 1)
        };

        batch.IsExpired(new DateOnly(2026, 8, 12)).Should().BeTrue();
    }

    [Fact]
    public void CanBeSold_ReturnsFalseForInactiveBatch()
    {
        var batch = new MedicineBatch
        {
            ExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(6)),
            RemainingQuantity = 10,
            IsActive = false
        };

        batch.CanBeSold(1).Should().BeFalse();
    }
}
