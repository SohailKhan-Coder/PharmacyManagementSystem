using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;

namespace PharmacyManagementSystem.Mvc.Models.Suppliers;

public sealed class SupplierFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Supplier name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    [Display(Name = "Supplier Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Contact person cannot exceed 100 characters.")]
    [Display(Name = "Contact Person")]
    public string? ContactPerson { get; set; }

    [StringLength(20, ErrorMessage = "Phone cannot exceed 20 characters.")]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(500, ErrorMessage = "Address cannot exceed 500 characters.")]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Display(Name = "Linked Company")]
    public Guid? CompanyId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<SelectListItem> Companies { get; set; } = [];

    public bool IsEdit => Id.HasValue;

    public static SupplierFormViewModel FromDto(SupplierDto dto) =>
        new()
        {
            Id = dto.Id,
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            CompanyId = dto.CompanyId,
            IsActive = dto.IsActive
        };

    public CreateSupplierRequest ToCreateRequest() =>
        new()
        {
            Name = Name.Trim(),
            ContactPerson = NullIfWhiteSpace(ContactPerson),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            CompanyId = CompanyId == Guid.Empty ? null : CompanyId,
            IsActive = IsActive
        };

    public UpdateSupplierRequest ToUpdateRequest() =>
        new()
        {
            Name = Name.Trim(),
            ContactPerson = NullIfWhiteSpace(ContactPerson),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            CompanyId = CompanyId == Guid.Empty ? null : CompanyId,
            IsActive = IsActive
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
