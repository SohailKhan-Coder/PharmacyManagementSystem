namespace PharmacyManagementSystem.Domain.Enums;

public enum PaymentStatus
{
    Unpaid = 0,
    Paid = 1,
    PartiallyPaid = 2,
    Cancelled = 3,
    Failed = 4,
    Refunded = 5
}
