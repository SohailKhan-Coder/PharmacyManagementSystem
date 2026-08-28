using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class SalePaymentRequest
{
    public PaymentMethod PaymentMethod { get; set; }

    public decimal AmountReceived { get; set; }

    public string? TransactionReference { get; set; }
}
