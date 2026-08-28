namespace PharmacyManagementSystem.Domain.Entities;

public class Company : Common.AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public ICollection<Supplier> Suppliers { get; set; } = [];
}
