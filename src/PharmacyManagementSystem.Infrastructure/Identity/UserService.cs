using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;

namespace PharmacyManagementSystem.Infrastructure.Identity;

public sealed class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public UserService(
        UserManager<ApplicationUser> userManager,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _userManager = userManager;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<UserListItemDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var usersQuery = _userManager.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            usersQuery = usersQuery.Where(user =>
                (user.Email != null && user.Email.Contains(search)) ||
                user.FirstName.Contains(search) ||
                user.LastName.Contains(search));
        }

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(user => user.IsActive == query.IsActive.Value);
        }

        usersQuery = usersQuery.OrderBy(user => user.Email);

        var paged = await usersQuery.ToPagedResultAsync(query, cancellationToken);
        var items = new List<UserListItemDto>();

        foreach (var user in paged.Items)
        {
            var roles = await _userManager.GetRolesAsync(user);
            items.Add(MapToListItem(user, roles));
        }

        return new PagedResult<UserListItemDto>
        {
            Items = items,
            Page = paged.Page,
            PageSize = paged.PageSize,
            TotalCount = paged.TotalCount
        };
    }

    public async Task<UserListItemDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundAppException($"User with ID '{id}' was not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return MapToListItem(user, roles);
    }

    public async Task<UserListItemDto> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString())
            ?? throw new NotFoundAppException($"User with ID '{id}' was not found.");

        EnsureCanManageRole(request.Role, user);

        var currentRoles = await _userManager.GetRolesAsync(user);
        var previousRole = currentRoles.FirstOrDefault() ?? string.Empty;
        var roleChanged = !string.Equals(previousRole, request.Role, StringComparison.OrdinalIgnoreCase);

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            var errors = string.Join(" ", updateResult.Errors.Select(error => error.Description));
            throw new BadRequestAppException(errors);
        }

        if (roleChanged)
        {
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, request.Role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(" ", roleResult.Errors.Select(error => error.Description));
                throw new BadRequestAppException(errors);
            }

            await _auditService.LogAsync(
                AuditAction.RoleChanged,
                "User",
                user.Id,
                $"Role changed from '{previousRole}' to '{request.Role}' for {user.Email}.",
                cancellationToken: cancellationToken);
        }

        await _auditService.LogAsync(
            AuditAction.UserUpdated,
            "User",
            user.Id,
            $"Updated user {user.Email}. Active={request.IsActive}.",
            cancellationToken: cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        return MapToListItem(user, roles);
    }

    private void EnsureCanManageRole(string requestedRole, ApplicationUser targetUser)
    {
        if (requestedRole == Roles.SuperAdmin &&
            !_currentUserService.Roles.Contains(Roles.SuperAdmin))
        {
            throw new UnauthorizedAppException("Only SuperAdmin can assign the SuperAdmin role.");
        }

        if (_currentUserService.UserId == targetUser.Id &&
            _currentUserService.Roles.Contains(Roles.SuperAdmin) &&
            requestedRole != Roles.SuperAdmin)
        {
            throw new BadRequestAppException("SuperAdmin cannot remove their own SuperAdmin role.");
        }
    }

    private static UserListItemDto MapToListItem(ApplicationUser user, IList<string> roles) =>
        new()
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            IsActive = user.IsActive,
            Roles = roles.ToList(),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
}
