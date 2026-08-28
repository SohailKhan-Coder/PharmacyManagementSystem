using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.UnitTests.Common;

public sealed class ReturnReasonRulesTests
{
    [Theory]
    [InlineData(ReturnReason.CustomerReturned, true)]
    [InlineData(ReturnReason.WrongMedicine, true)]
    [InlineData(ReturnReason.DamagedMedicine, false)]
    [InlineData(ReturnReason.ExpiredMedicine, false)]
    [InlineData(ReturnReason.Other, false)]
    public void RestoresToSellableStock_MatchesExpected(ReturnReason reason, bool expected)
    {
        ReturnReasonRules.RestoresToSellableStock(reason).Should().Be(expected);
    }
}
