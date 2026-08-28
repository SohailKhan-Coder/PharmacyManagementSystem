using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Companies;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ICompanyApiService
{
    Task<IReadOnlyList<CompanyDto>> GetActiveLookupAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<CompanyDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CompanyDto> CreateAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default);

    Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class CompanyApiService : ICompanyApiService
{
    private readonly PharmacyApiHttpClient _api;

    public CompanyApiService(PharmacyApiHttpClient api) => _api = api;

    public async Task<IReadOnlyList<CompanyDto>> GetActiveLookupAsync(CancellationToken cancellationToken = default)
    {
        var url = "api/companies?" + PharmacyApiHttpClient.BuildPaginationQuery(1, 100, isActive: true);
        var result = await _api.GetAsync<PagedResult<CompanyDto>>(url, cancellationToken);
        return result.Items;
    }

    public Task<PagedResult<CompanyDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/companies?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<CompanyDto>>(url, cancellationToken);
    }

    public Task<CompanyDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<CompanyDto>($"api/companies/{id}", cancellationToken);

    public Task<CompanyDto> CreateAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<CompanyDto>("api/companies", request, cancellationToken);

    public Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyRequest request, CancellationToken cancellationToken = default) =>
        _api.PutAsync<CompanyDto>($"api/companies/{id}", request, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.DeleteAsync($"api/companies/{id}", cancellationToken);
}
