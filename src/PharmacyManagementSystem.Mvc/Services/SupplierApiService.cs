using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ISupplierApiService
{
    Task<PagedResult<SupplierDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<SupplierDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);

    Task<SupplierDto> UpdateAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class SupplierApiService : ISupplierApiService
{
    private readonly PharmacyApiHttpClient _api;

    public SupplierApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<SupplierDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/suppliers?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<SupplierDto>>(url, cancellationToken);
    }

    public Task<SupplierDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SupplierDto>($"api/suppliers/{id}", cancellationToken);

    public Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SupplierDto>("api/suppliers", request, cancellationToken);

    public Task<SupplierDto> UpdateAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken = default) =>
        _api.PutAsync<SupplierDto>($"api/suppliers/{id}", request, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/suppliers/{id}", cancellationToken);
}
