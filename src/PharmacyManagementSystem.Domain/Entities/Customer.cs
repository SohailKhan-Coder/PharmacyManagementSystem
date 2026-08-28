namespace PharmacyManagementSystem.Domain.Entities;

public class Customer : Common.AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public decimal OpeningBalance { get; set; }

    public ICollection<CustomerLedgerEntry> LedgerEntries { get; set; } = [];

    public ICollection<CustomerAccountPayment> AccountPayments { get; set; } = [];
}
