using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Infrastructure.Common;

public sealed record PaymentVerificationResult(
    bool IsSuccessful,
    PaymentStatus Status,
    decimal ChangeAmount,
    string? ErrorMessage);

public static class PaymentVerification
{
    public static PaymentVerificationResult Verify(
        PaymentMethod paymentMethod,
        decimal totalAmount,
        decimal amountReceived,
        string? transactionReference)
    {
        if (totalAmount < 0)
        {
            return Fail("Sale total cannot be negative.");
        }

        if (amountReceived < 0)
        {
            return Fail("Payment amount cannot be negative.");
        }

        return paymentMethod switch
        {
            PaymentMethod.Cash => VerifyCash(totalAmount, amountReceived),
            PaymentMethod.Card => VerifyExactPayment(
                totalAmount,
                amountReceived,
                transactionReference,
                "Card"),
            PaymentMethod.BankTransfer => VerifyExactPayment(
                totalAmount,
                amountReceived,
                transactionReference,
                "Bank transfer"),
            PaymentMethod.Credit => VerifyCredit(totalAmount, amountReceived),
            _ => Fail("Unsupported payment method.")
        };
    }

    private static PaymentVerificationResult VerifyCash(decimal totalAmount, decimal amountReceived)
    {
        if (amountReceived < totalAmount)
        {
            return Fail($"Insufficient cash. Required: {totalAmount:F2}, received: {amountReceived:F2}.");
        }

        return Success(PaymentStatus.Paid, amountReceived - totalAmount);
    }

    private static PaymentVerificationResult VerifyExactPayment(
        decimal totalAmount,
        decimal amountReceived,
        string? transactionReference,
        string methodLabel)
    {
        if (string.IsNullOrWhiteSpace(transactionReference))
        {
            return Fail($"{methodLabel} payments require a transaction reference.");
        }

        if (amountReceived != totalAmount)
        {
            return Fail($"{methodLabel} payment must equal the sale total exactly.");
        }

        return Success(PaymentStatus.Paid, 0m);
    }

    private static PaymentVerificationResult VerifyCredit(decimal totalAmount, decimal amountReceived)
    {
        if (amountReceived > totalAmount)
        {
            return Fail("Credit payment cannot exceed the sale total.");
        }

        if (amountReceived == totalAmount)
        {
            return Success(PaymentStatus.Paid, 0m);
        }

        if (amountReceived > 0)
        {
            return Success(PaymentStatus.PartiallyPaid, 0m);
        }

        return Success(PaymentStatus.Unpaid, 0m);
    }

    private static PaymentVerificationResult Success(PaymentStatus status, decimal changeAmount) =>
        new(true, status, changeAmount, null);

    private static PaymentVerificationResult Fail(string message) =>
        new(false, PaymentStatus.Failed, 0m, message);
}
