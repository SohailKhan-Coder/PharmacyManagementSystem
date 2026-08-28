using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class SupplierAccountPayment : Common.BaseEntity
{
    public Guid SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public Guid? LedgerEntryId { get; set; }

    public SupplierLedgerEntry? LedgerEntry { get; set; }
}
