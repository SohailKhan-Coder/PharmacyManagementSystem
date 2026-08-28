using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;

namespace PharmacyManagementSystem.Mvc.Models.Medicines;

public sealed class MedicineListViewModel
{
    public PagedResult<MedicineDto> Result { get; set; } = new();

    public string? Search { get; set; }

    public string? Barcode { get; set; }

    public bool? IsActive { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public bool CanManage { get; set; }
}

public sealed class MedicineDetailsViewModel
{
    public MedicineDetailDto Medicine { get; set; } = new();

    public bool CanManage { get; set; }
}

public sealed class MedicineFormViewModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Medicine name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    [Display(Name = "Medicine Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Generic name cannot exceed 200 characters.")]
    [Display(Name = "Generic Name")]
    public string? GenericName { get; set; }

    [StringLength(200, ErrorMessage = "Brand name cannot exceed 200 characters.")]
    [Display(Name = "Brand Name")]
    public string? BrandName { get; set; }

    [Required(ErrorMessage = "Barcode is required.")]
    [StringLength(100, ErrorMessage = "Barcode cannot exceed 100 characters.")]
    [Display(Name = "Barcode")]
    public string Barcode { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Strength cannot exceed 100 characters.")]
    [Display(Name = "Strength")]
    public string? Strength { get; set; }

    [StringLength(100, ErrorMessage = "Dosage form cannot exceed 100 characters.")]
    [Display(Name = "Dosage Form")]
    public string? DosageForm { get; set; }

    [StringLength(50, ErrorMessage = "Unit cannot exceed 50 characters.")]
    [Display(Name = "Unit")]
    public string? Unit { get; set; }

    [Display(Name = "Description")]
    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Category is required.")]
    [Display(Name = "Category")]
    public Guid CategoryId { get; set; }

    [Required(ErrorMessage = "Company is required.")]
    [Display(Name = "Company")]
    public Guid CompanyId { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder level must be zero or greater.")]
    [Display(Name = "Reorder Level")]
    public int ReorderLevel { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem> Categories { get; set; } = [];

    public IEnumerable<SelectListItem> Companies { get; set; } = [];

    public bool IsEdit => Id.HasValue;

    public static MedicineFormViewModel FromDetail(MedicineDetailDto medicine) =>
        new()
        {
            Id = medicine.Id,
            Name = medicine.Name,
            GenericName = medicine.GenericName,
            BrandName = medicine.BrandName,
            Barcode = medicine.Barcode,
            Strength = medicine.Strength,
            DosageForm = medicine.DosageForm,
            Unit = medicine.Unit,
            Description = medicine.Description,
            CategoryId = medicine.CategoryId,
            CompanyId = medicine.CompanyId,
            ReorderLevel = medicine.ReorderLevel,
            IsActive = medicine.IsActive
        };

    public CreateMedicineRequest ToCreateRequest() =>
        new()
        {
            Name = Name.Trim(),
            GenericName = TrimOptional(GenericName),
            BrandName = TrimOptional(BrandName),
            Barcode = Barcode.Trim(),
            Strength = TrimOptional(Strength),
            DosageForm = TrimOptional(DosageForm),
            Unit = TrimOptional(Unit),
            Description = TrimOptional(Description),
            CategoryId = CategoryId,
            CompanyId = CompanyId,
            ReorderLevel = ReorderLevel,
            IsActive = IsActive
        };

    public UpdateMedicineRequest ToUpdateRequest() =>
        new()
        {
            Name = Name.Trim(),
            GenericName = TrimOptional(GenericName),
            BrandName = TrimOptional(BrandName),
            Barcode = Barcode.Trim(),
            Strength = TrimOptional(Strength),
            DosageForm = TrimOptional(DosageForm),
            Unit = TrimOptional(Unit),
            Description = TrimOptional(Description),
            CategoryId = CategoryId,
            CompanyId = CompanyId,
            ReorderLevel = ReorderLevel,
            IsActive = IsActive
        };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CategoryId == Guid.Empty)
        {
            yield return new ValidationResult("Category is required.", [nameof(CategoryId)]);
        }

        if (CompanyId == Guid.Empty)
        {
            yield return new ValidationResult("Company is required.", [nameof(CompanyId)]);
        }
    }

    private static string? TrimOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
