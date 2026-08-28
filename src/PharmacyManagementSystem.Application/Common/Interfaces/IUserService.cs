using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Auth;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserListItemDto>> GetAllAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task<UserListItemDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserListItemDto> UpdateAsync(
        Guid id,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default);
}
