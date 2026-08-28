using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Customers;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ICustomerApiService
{
    Task<PagedResult<CustomerDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);

    Task<CustomerDto> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class CustomerApiService : ICustomerApiService
{
    private readonly PharmacyApiHttpClient _api;

    public CustomerApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<CustomerDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/customers?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<CustomerDto>>(url, cancellationToken);
    }

    public Task<CustomerDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<CustomerDto>($"api/customers/{id}", cancellationToken);

    public Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<CustomerDto>("api/customers", request, cancellationToken);

    public Task<CustomerDto> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken cancellationToken = default) =>
        _api.PutAsync<CustomerDto>($"api/customers/{id}", request, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/customers/{id}", cancellationToken);
}
