namespace PharmacyManagementSystem.Application.Common.Models.Categories;

public sealed class UpdateCategoryRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
