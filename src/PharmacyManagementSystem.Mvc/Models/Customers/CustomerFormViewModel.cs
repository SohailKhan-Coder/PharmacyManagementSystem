using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models.Customers;

namespace PharmacyManagementSystem.Mvc.Models.Customers;

public sealed class CustomerFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    [Display(Name = "Customer Name")]
    public string Name { get; set; } = string.Empty;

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

    public static CustomerFormViewModel FromDto(CustomerDto dto) =>
        new()
        {
            Id = dto.Id,
            Name = dto.Name,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            IsActive = dto.IsActive
        };

    public CreateCustomerRequest ToCreateRequest() =>
        new()
        {
            Name = Name.Trim(),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            IsActive = IsActive
        };

    public UpdateCustomerRequest ToUpdateRequest() =>
        new()
        {
            Name = Name.Trim(),
            Phone = NullIfWhiteSpace(Phone),
            Email = NullIfWhiteSpace(Email),
            Address = NullIfWhiteSpace(Address),
            IsActive = IsActive
        };

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
