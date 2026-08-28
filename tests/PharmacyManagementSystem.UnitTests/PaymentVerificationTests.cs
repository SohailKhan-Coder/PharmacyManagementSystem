using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.UnitTests;

public sealed class PaymentVerificationTests
{
    [Fact]
    public void Cash_ExactPayment_IsPaidWithNoChange()
    {
        var result = PaymentVerification.Verify(PaymentMethod.Cash, 100m, 100m, null);
        result.IsSuccessful.Should().BeTrue();
        result.Status.Should().Be(PaymentStatus.Paid);
        result.ChangeAmount.Should().Be(0m);
    }

    [Fact]
    public void Cash_Overpayment_ReturnsChange()
    {
        var result = PaymentVerification.Verify(PaymentMethod.Cash, 100m, 150m, null);
        result.IsSuccessful.Should().BeTrue();
        result.ChangeAmount.Should().Be(50m);
    }

    [Fact]
    public void Cash_InsufficientPayment_Fails()
    {
        var result = PaymentVerification.Verify(PaymentMethod.Cash, 100m, 50m, null);
        result.IsSuccessful.Should().BeFalse();
    }

    [Fact]
    public void Card_RequiresReferenceAndExactAmount()
    {
        PaymentVerification.Verify(PaymentMethod.Card, 100m, 100m, null).IsSuccessful.Should().BeFalse();
        PaymentVerification.Verify(PaymentMethod.Card, 100m, 90m, "TXN-1").IsSuccessful.Should().BeFalse();
        PaymentVerification.Verify(PaymentMethod.Card, 100m, 100m, "TXN-1").IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Credit_AllowsUnpaidSale()
    {
        var result = PaymentVerification.Verify(PaymentMethod.Credit, 100m, 0m, null);
        result.IsSuccessful.Should().BeTrue();
        result.Status.Should().Be(PaymentStatus.Unpaid);
    }

    [Fact]
    public void NegativeAmount_Fails()
    {
        PaymentVerification.Verify(PaymentMethod.Cash, 100m, -1m, null).IsSuccessful.Should().BeFalse();
    }
}
