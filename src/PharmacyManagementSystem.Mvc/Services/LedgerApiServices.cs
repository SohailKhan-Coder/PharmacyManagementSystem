using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ICustomerLedgerApiService
{
    Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(Guid customerId, LedgerQuery query, CancellationToken cancellationToken = default);

    Task<AccountStatementDto> GetStatementAsync(Guid customerId, LedgerQuery query, CancellationToken cancellationToken = default);

    Task<decimal> GetBalanceAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<CustomerPaymentDto> RecordPaymentAsync(Guid customerId, RecordCustomerPaymentRequest request, CancellationToken cancellationToken = default);
}

public sealed class CustomerLedgerApiService : ICustomerLedgerApiService
{
    private readonly PharmacyApiHttpClient _api;

    public CustomerLedgerApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/customers/outstanding?" + PharmacyApiHttpClient.BuildPaginationQuery(query.Page, query.PageSize, query.Search);
        return _api.GetAsync<PagedResult<OutstandingBalanceDto>>(url, cancellationToken);
    }

    public Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(Guid customerId, LedgerQuery query, CancellationToken cancellationToken = default)
    {
        var url = $"api/customers/{customerId}/ledger?" + BuildLedgerQuery(query);
        return _api.GetAsync<PagedResult<LedgerEntryDto>>(url, cancellationToken);
    }

    public Task<AccountStatementDto> GetStatementAsync(Guid customerId, LedgerQuery query, CancellationToken cancellationToken = default)
    {
        var url = $"api/customers/{customerId}/statement?" + BuildLedgerQuery(query);
        return _api.GetAsync<AccountStatementDto>(url, cancellationToken);
    }

    public Task<decimal> GetBalanceAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        _api.GetAsync<decimal>($"api/customers/{customerId}/balance", cancellationToken);

    public Task<CustomerPaymentDto> RecordPaymentAsync(Guid customerId, RecordCustomerPaymentRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<CustomerPaymentDto>($"api/customers/{customerId}/payments", request, cancellationToken);

    private static string BuildLedgerQuery(LedgerQuery query)
    {
        var parts = PharmacyApiHttpClient.BuildPaginationQuery(query.Page, query.PageSize, query.Search);
        if (query.FromDate.HasValue)
        {
            parts += $"&fromDate={query.FromDate.Value:yyyy-MM-dd}";
        }

        if (query.ToDate.HasValue)
        {
            parts += $"&toDate={query.ToDate.Value:yyyy-MM-dd}";
        }

        return parts;
    }
}

public interface ISupplierLedgerApiService
{
    Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(Guid supplierId, LedgerQuery query, CancellationToken cancellationToken = default);

    Task<AccountStatementDto> GetStatementAsync(Guid supplierId, LedgerQuery query, CancellationToken cancellationToken = default);

    Task<decimal> GetBalanceAsync(Guid supplierId, CancellationToken cancellationToken = default);

    Task<SupplierPaymentDto> RecordPaymentAsync(Guid supplierId, RecordSupplierPaymentRequest request, CancellationToken cancellationToken = default);
}

public sealed class SupplierLedgerApiService : ISupplierLedgerApiService
{
    private readonly PharmacyApiHttpClient _api;

    public SupplierLedgerApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/suppliers/outstanding?" + PharmacyApiHttpClient.BuildPaginationQuery(query.Page, query.PageSize, query.Search);
        return _api.GetAsync<PagedResult<OutstandingBalanceDto>>(url, cancellationToken);
    }

    public Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(Guid supplierId, LedgerQuery query, CancellationToken cancellationToken = default)
    {
        var url = $"api/suppliers/{supplierId}/ledger?" + BuildLedgerQuery(query);
        return _api.GetAsync<PagedResult<LedgerEntryDto>>(url, cancellationToken);
    }

    public Task<AccountStatementDto> GetStatementAsync(Guid supplierId, LedgerQuery query, CancellationToken cancellationToken = default)
    {
        var url = $"api/suppliers/{supplierId}/statement?" + BuildLedgerQuery(query);
        return _api.GetAsync<AccountStatementDto>(url, cancellationToken);
    }

    public Task<decimal> GetBalanceAsync(Guid supplierId, CancellationToken cancellationToken = default) =>
        _api.GetAsync<decimal>($"api/suppliers/{supplierId}/balance", cancellationToken);

    public Task<SupplierPaymentDto> RecordPaymentAsync(Guid supplierId, RecordSupplierPaymentRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SupplierPaymentDto>($"api/suppliers/{supplierId}/payments", request, cancellationToken);

    private static string BuildLedgerQuery(LedgerQuery query)
    {
        var parts = PharmacyApiHttpClient.BuildPaginationQuery(query.Page, query.PageSize, query.Search);
        if (query.FromDate.HasValue)
        {
            parts += $"&fromDate={query.FromDate.Value:yyyy-MM-dd}";
        }

        if (query.ToDate.HasValue)
        {
            parts += $"&toDate={query.ToDate.Value:yyyy-MM-dd}";
        }

        return parts;
    }
}
