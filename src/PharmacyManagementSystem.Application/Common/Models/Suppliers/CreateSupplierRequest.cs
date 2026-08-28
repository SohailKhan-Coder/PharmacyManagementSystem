namespace PharmacyManagementSystem.Application.Common.Models.Suppliers;

public sealed class CreateSupplierRequest
{
    public string Name { get; set; } = string.Empty;

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public Guid? CompanyId { get; set; }

    public bool IsActive { get; set; } = true;

    public decimal OpeningBalance { get; set; }
}
