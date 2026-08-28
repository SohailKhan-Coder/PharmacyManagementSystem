using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Auth;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IUserApiService
{
    Task<PagedResult<UserListItemDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<UserListItemDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<UserListItemDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);

    Task<UserListItemDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}

public sealed class UserApiService : IUserApiService
{
    private readonly PharmacyApiHttpClient _api;

    public UserApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<UserListItemDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/users?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<UserListItemDto>>(url, cancellationToken);
    }

    public Task<UserListItemDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<UserListItemDto>($"api/users/{id}", cancellationToken);

    public Task<UserListItemDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default) =>
        _api.PutAsync<UserListItemDto>($"api/users/{id}", request, cancellationToken);

    public async Task<UserListItemDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _api.PostAsync<AuthResponse>("api/auth/register", request, cancellationToken);
        return new UserListItemDto
        {
            Id = response.User.Id,
            Email = response.User.Email,
            FirstName = response.User.FirstName,
            LastName = response.User.LastName,
            FullName = response.User.FullName,
            IsActive = true,
            Roles = response.User.Roles
        };
    }
}
