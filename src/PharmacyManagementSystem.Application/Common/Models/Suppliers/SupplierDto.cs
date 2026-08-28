namespace PharmacyManagementSystem.Application.Common.Models.Suppliers;

public sealed class SupplierDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public Guid? CompanyId { get; set; }

    public string? CompanyName { get; set; }

    public bool IsActive { get; set; }

    public decimal OpeningBalance { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
