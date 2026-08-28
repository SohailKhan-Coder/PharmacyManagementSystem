using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class SupplierLedgerEntry : Common.BaseEntity
{
    public Guid SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public SupplierLedgerTransactionType TransactionType { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public Guid? ReferenceId { get; set; }

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }

    public decimal BalanceAfter { get; set; }

    public DateTime EntryDate { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public string? Notes { get; set; }
}
