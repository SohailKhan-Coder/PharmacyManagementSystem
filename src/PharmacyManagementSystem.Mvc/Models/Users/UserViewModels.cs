using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Mvc.Models.Users;

public sealed class UserListViewModel
{
    public PagedResult<UserListItemDto> Result { get; set; } = new();

    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public string? ErrorMessage { get; set; }
}

public sealed class UserDetailsViewModel
{
    public UserListItemDto Item { get; set; } = new();

    public bool CanAssignSuperAdmin { get; set; }

    public string? ErrorMessage { get; set; }
}

public sealed class UserFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = Roles.Pharmacist;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "Initial Password")]
    public string? Password { get; set; }

    public bool IsEdit => Id.HasValue;

    public IReadOnlyList<string> AvailableRoles { get; set; } = Roles.All;

    public static UserFormViewModel FromDto(UserListItemDto dto, IReadOnlyList<string> availableRoles) =>
        new()
        {
            Id = dto.Id,
            Email = dto.Email,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Role = dto.Roles.FirstOrDefault() ?? Roles.Pharmacist,
            IsActive = dto.IsActive,
            AvailableRoles = availableRoles
        };

    public RegisterRequest ToRegisterRequest() =>
        new()
        {
            Email = Email.Trim(),
            Password = Password ?? string.Empty,
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            Role = Role
        };

    public UpdateUserRequest ToUpdateRequest() =>
        new()
        {
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            IsActive = IsActive,
            Role = Role
        };
}
