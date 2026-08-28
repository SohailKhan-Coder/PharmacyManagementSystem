using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models.Categories;

namespace PharmacyManagementSystem.Mvc.Models.Categories;

public sealed class CategoryFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
    [Display(Name = "Category Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public bool IsEdit => Id.HasValue;

    public static CategoryFormViewModel FromDto(CategoryDto dto) =>
        new()
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            IsActive = dto.IsActive
        };

    public CreateCategoryRequest ToCreateRequest() =>
        new()
        {
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            IsActive = IsActive
        };

    public UpdateCategoryRequest ToUpdateRequest() =>
        new()
        {
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            IsActive = IsActive
        };
}
