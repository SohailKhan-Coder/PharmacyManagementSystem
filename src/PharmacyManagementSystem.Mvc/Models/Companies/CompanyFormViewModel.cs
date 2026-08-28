using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models.Companies;

namespace PharmacyManagementSystem.Mvc.Models.Companies;

public sealed class CompanyFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    [Display(Name = "Company / Manufacturer Name")]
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

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public bool IsEdit => Id.HasValue;

    public static CompanyFormViewModel FromDto(CompanyDto dto) =>
        new()
        {
            Id = dto.Id,
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            IsActive = dto.IsActive
        };

    public CreateCompanyRequest ToCreateRequest() => MapToCreate();

    public UpdateCompanyRequest ToUpdateRequest() => MapToUpdate();

    private CreateCompanyRequest MapToCreate() =>
        new()
        {
            Name = Name.Trim(),
            ContactPerson = NullIfWhiteSpace(ContactPerson),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            IsActive = IsActive
        };

    private UpdateCompanyRequest MapToUpdate() =>
        new()
        {
            Name = Name.Trim(),
            ContactPerson = NullIfWhiteSpace(ContactPerson),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            IsActive = IsActive
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
