using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Purchases;

public sealed class UpdatePurchasePaymentStatusRequest
{
    public PaymentStatus PaymentStatus { get; set; }
}
