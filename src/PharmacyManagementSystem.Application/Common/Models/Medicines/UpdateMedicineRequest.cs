namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public sealed class UpdateMedicineRequest
{
    public string Name { get; set; } = string.Empty;

    public string? GenericName { get; set; }

    public string? BrandName { get; set; }

    public string Barcode { get; set; } = string.Empty;

    public string? Strength { get; set; }

    public string? DosageForm { get; set; }

    public string? Unit { get; set; }

    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public Guid CompanyId { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsActive { get; set; } = true;
}
