using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Categories;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ICategoryApiService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveLookupAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<CategoryDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class CategoryApiService : ICategoryApiService
{
    private readonly PharmacyApiHttpClient _api;

    public CategoryApiService(PharmacyApiHttpClient api) => _api = api;

    public async Task<IReadOnlyList<CategoryDto>> GetActiveLookupAsync(CancellationToken cancellationToken = default)
    {
        var url = "api/categories?" + PharmacyApiHttpClient.BuildPaginationQuery(1, 100, isActive: true);
        var result = await _api.GetAsync<PagedResult<CategoryDto>>(url, cancellationToken);
        return result.Items;
    }

    public Task<PagedResult<CategoryDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/categories?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<CategoryDto>>(url, cancellationToken);
    }

    public Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<CategoryDto>($"api/categories/{id}", cancellationToken);

    public Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<CategoryDto>("api/categories", request, cancellationToken);

    public Task<CategoryDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default) =>
        _api.PutAsync<CategoryDto>($"api/categories/{id}", request, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/categories/{id}", cancellationToken);
}
