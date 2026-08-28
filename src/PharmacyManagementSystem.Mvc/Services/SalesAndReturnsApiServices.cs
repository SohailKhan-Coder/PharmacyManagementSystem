using System.Text;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;

namespace PharmacyManagementSystem.Mvc.Services;

public interface ISaleApiService
{
    Task<PagedResult<SaleDto>> GetPagedAsync(SaleListQuery query, CancellationToken cancellationToken = default);

    Task<SaleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SaleDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalePreviewDto> PreviewTotalAsync(SalePreviewRequest request, CancellationToken cancellationToken = default);

    Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default);

    Task<SaleDto> RefundPaymentAsync(Guid saleId, RefundPaymentRequest request, CancellationToken cancellationToken = default);
}

public sealed class SaleApiService : ISaleApiService
{
    private readonly PharmacyApiHttpClient _api;

    public SaleApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<SaleDto>> GetPagedAsync(SaleListQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/sales?" + BuildSaleListQuery(query);
        return _api.GetAsync<PagedResult<SaleDto>>(url, cancellationToken);
    }

    public Task<SaleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SaleDto>($"api/sales/{id}", cancellationToken);

    public Task<SaleDto> GetInvoiceAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SaleDto>($"api/sales/{id}/invoice", cancellationToken);

    public Task<SalePreviewDto> PreviewTotalAsync(SalePreviewRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SalePreviewDto>("api/sales/preview-total", request, cancellationToken);

    public Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SaleDto>("api/sales", request, cancellationToken);

    public Task<SaleDto> RefundPaymentAsync(Guid saleId, RefundPaymentRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SaleDto>($"api/sales/{saleId}/payments/refund", request, cancellationToken);

    internal static string BuildSaleListQuery(SaleListQuery query)
    {
        var builder = new StringBuilder(PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive));

        if (query.DateFrom.HasValue)
        {
            builder.Append("&dateFrom=").Append(Uri.EscapeDataString(query.DateFrom.Value.ToString("yyyy-MM-dd")));
        }

        if (query.DateTo.HasValue)
        {
            builder.Append("&dateTo=").Append(Uri.EscapeDataString(query.DateTo.Value.ToString("yyyy-MM-dd")));
        }

        return builder.ToString();
    }
}

public interface ISalesReturnApiService
{
    Task<PagedResult<SalesReturnDto>> GetPagedAsync(ReturnListQuery query, CancellationToken cancellationToken = default);

    Task<SalesReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalesReturnDto> CreateAsync(CreateSalesReturnRequest request, CancellationToken cancellationToken = default);
}

public sealed class SalesReturnApiService : ISalesReturnApiService
{
    private readonly PharmacyApiHttpClient _api;

    public SalesReturnApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<SalesReturnDto>> GetPagedAsync(ReturnListQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/sales-returns?" + BuildReturnListQuery(query);
        return _api.GetAsync<PagedResult<SalesReturnDto>>(url, cancellationToken);
    }

    public Task<SalesReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SalesReturnDto>($"api/sales-returns/{id}", cancellationToken);

    public Task<SalesReturnDto> CreateAsync(CreateSalesReturnRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<SalesReturnDto>("api/sales-returns", request, cancellationToken);

    internal static string BuildReturnListQuery(ReturnListQuery query)
    {
        var builder = new StringBuilder(PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive));

        if (query.DateFrom.HasValue)
        {
            builder.Append("&dateFrom=").Append(Uri.EscapeDataString(query.DateFrom.Value.ToString("yyyy-MM-dd")));
        }

        if (query.DateTo.HasValue)
        {
            builder.Append("&dateTo=").Append(Uri.EscapeDataString(query.DateTo.Value.ToString("yyyy-MM-dd")));
        }

        return builder.ToString();
    }
}

public interface IPurchaseApiService
{
    Task<PagedResult<PurchaseDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<PurchaseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PurchaseDto> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken = default);

    Task<PurchaseDto> UpdatePaymentStatusAsync(Guid id, UpdatePurchasePaymentStatusRequest request, CancellationToken cancellationToken = default);
}

public sealed class PurchaseApiService : IPurchaseApiService
{
    private readonly PharmacyApiHttpClient _api;

    public PurchaseApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<PurchaseDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/purchases?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        return _api.GetAsync<PagedResult<PurchaseDto>>(url, cancellationToken);
    }

    public Task<PurchaseDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PurchaseDto>($"api/purchases/{id}", cancellationToken);

    public Task<PurchaseDto> CreateAsync(CreatePurchaseRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<PurchaseDto>("api/purchases", request, cancellationToken);

    public Task<PurchaseDto> UpdatePaymentStatusAsync(Guid id, UpdatePurchasePaymentStatusRequest request, CancellationToken cancellationToken = default) =>
        _api.PatchAsync<PurchaseDto>($"api/purchases/{id}/payment-status", request, cancellationToken);
}

public interface IPurchaseReturnApiService
{
    Task<PagedResult<PurchaseReturnDto>> GetPagedAsync(ReturnListQuery query, CancellationToken cancellationToken = default);

    Task<PurchaseReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnRequest request, CancellationToken cancellationToken = default);
}

public sealed class PurchaseReturnApiService : IPurchaseReturnApiService
{
    private readonly PharmacyApiHttpClient _api;

    public PurchaseReturnApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<PurchaseReturnDto>> GetPagedAsync(ReturnListQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/purchase-returns?" + SalesReturnApiService.BuildReturnListQuery(query);
        return _api.GetAsync<PagedResult<PurchaseReturnDto>>(url, cancellationToken);
    }

    public Task<PurchaseReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PurchaseReturnDto>($"api/purchase-returns/{id}", cancellationToken);

    public Task<PurchaseReturnDto> CreateAsync(CreatePurchaseReturnRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<PurchaseReturnDto>("api/purchase-returns", request, cancellationToken);
}

public interface IInventoryApiService
{
    Task<MedicineStockDto> GetStockByMedicineAsync(Guid medicineId, CancellationToken cancellationToken = default);

    Task<PagedResult<StockSummaryDto>> GetCurrentStockPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockSummaryDto>> GetLowStockAsync(CancellationToken cancellationToken = default);

    Task<InventoryHistoryDto> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<InventoryHistoryDto>> GetHistoryAsync(InventoryHistoryQuery query, CancellationToken cancellationToken = default);
}

public sealed class InventoryApiService : IInventoryApiService
{
    private readonly PharmacyApiHttpClient _api;

    public InventoryApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<MedicineStockDto> GetStockByMedicineAsync(Guid medicineId, CancellationToken cancellationToken = default) =>
        _api.GetAsync<MedicineStockDto>($"api/inventory/stock/medicines/{medicineId}", cancellationToken);

    public Task<PagedResult<StockSummaryDto>> GetCurrentStockPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var url = "api/inventory/stock?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page,
            query.PageSize,
            query.Search,
            query.IsActive);

        return _api.GetAsync<PagedResult<StockSummaryDto>>(url, cancellationToken);
    }

    public Task<IReadOnlyList<StockSummaryDto>> GetLowStockAsync(CancellationToken cancellationToken = default) =>
        _api.GetAsync<IReadOnlyList<StockSummaryDto>>("api/inventory/low-stock", cancellationToken);

    public Task<InventoryHistoryDto> AdjustStockAsync(StockAdjustmentRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<InventoryHistoryDto>("api/inventory/adjustments", request, cancellationToken);

    public Task<PagedResult<InventoryHistoryDto>> GetHistoryAsync(InventoryHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var url = "api/inventory/history?" + PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive);
        if (query.MedicineId.HasValue)
        {
            url += $"&medicineId={query.MedicineId.Value}";
        }

        if (query.MedicineBatchId.HasValue)
        {
            url += $"&medicineBatchId={query.MedicineBatchId.Value}";
        }

        return _api.GetAsync<PagedResult<InventoryHistoryDto>>(url, cancellationToken);
    }
}
