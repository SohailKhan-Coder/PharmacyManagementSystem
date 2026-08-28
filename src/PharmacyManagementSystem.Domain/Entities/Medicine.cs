namespace PharmacyManagementSystem.Domain.Entities;

public class Medicine : Common.AuditableEntity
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

    public Category Category { get; set; } = null!;

    public Guid CompanyId { get; set; }

    public Company Company { get; set; } = null!;

    public int ReorderLevel { get; set; }

    public ICollection<MedicineBatch> Batches { get; set; } = [];
}
