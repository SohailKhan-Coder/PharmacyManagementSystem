namespace PharmacyManagementSystem.Domain.Entities;

public class Supplier : Common.AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public Guid? CompanyId { get; set; }

    public Company? Company { get; set; }

    public decimal OpeningBalance { get; set; }

    public ICollection<SupplierLedgerEntry> LedgerEntries { get; set; } = [];

    public ICollection<SupplierAccountPayment> AccountPayments { get; set; } = [];
}
