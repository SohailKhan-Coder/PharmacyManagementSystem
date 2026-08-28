using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class CustomerAccountPayment : Common.BaseEntity
{
    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public CustomerLedgerEntry? LedgerEntry { get; set; }
}
