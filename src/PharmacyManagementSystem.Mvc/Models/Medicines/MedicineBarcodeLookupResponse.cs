namespace PharmacyManagementSystem.Mvc.Models.Medicines;

public sealed class MedicineBarcodeLookupResponse
{
    public bool Success { get; set; }

    public bool Found { get; set; }

    public string? Error { get; set; }

    public string? Barcode { get; set; }

    public Guid? ExistingMedicineId { get; set; }

    public bool IsActive { get; set; }

    public string? Name { get; set; }

    public string? GenericName { get; set; }

    public string? BrandName { get; set; }

    public string? Strength { get; set; }

    public string? DosageForm { get; set; }

    public string? Unit { get; set; }

    public string? Description { get; set; }

    public Guid? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public Guid? CompanyId { get; set; }

    public string? CompanyName { get; set; }

    public int ReorderLevel { get; set; }
}
