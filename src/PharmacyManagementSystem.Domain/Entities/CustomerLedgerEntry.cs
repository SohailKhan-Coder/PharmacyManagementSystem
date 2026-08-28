using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class CustomerLedgerEntry : Common.BaseEntity
{
    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public CustomerLedgerTransactionType TransactionType { get; set; }

    public string ReferenceNumber { get; set; } = string.Empty;

    public Guid? ReferenceId { get; set; }

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }

    public decimal BalanceAfter { get; set; }

    public DateTime EntryDate { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public string? Notes { get; set; }
}
