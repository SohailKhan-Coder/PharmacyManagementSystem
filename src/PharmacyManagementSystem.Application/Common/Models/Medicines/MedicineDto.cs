namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public class MedicineDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? GenericName { get; set; }

    public string? BrandName { get; set; }

    public string Barcode { get; set; } = string.Empty;

    public string? Strength { get; set; }

    public string? DosageForm { get; set; }

    public string? Unit { get; set; }

    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public Guid CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public int ReorderLevel { get; set; }

    public int TotalRemainingQuantity { get; set; }

    public int SellableQuantity { get; set; }

    public bool IsLowStock { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
