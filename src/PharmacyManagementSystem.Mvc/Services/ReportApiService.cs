using System.Text;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IReportApiService
{
    Task<SalesReportResultDto> GetSalesReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);

    Task<PurchaseReportResultDto> GetPurchaseReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);

    Task<ProfitReportResultDto> GetProfitReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);

    Task<InventoryReportResultDto> GetInventoryReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);

    Task<LowStockReportResultDto> GetLowStockReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);

    Task<ExpiryReportResultDto> GetExpiryReportAsync(ExpiryReportQuery query, CancellationToken cancellationToken = default);

    Task<MedicineSalesReportResultDto> GetMedicineSalesReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default);
}

public sealed class ReportApiService : IReportApiService
{
    private readonly PharmacyApiHttpClient _api;

    public ReportApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<SalesReportResultDto> GetSalesReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SalesReportResultDto>("api/reports/sales?" + BuildReportQuery(query), cancellationToken);

    public Task<PurchaseReportResultDto> GetPurchaseReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PurchaseReportResultDto>("api/reports/purchases?" + BuildReportQuery(query), cancellationToken);

    public Task<ProfitReportResultDto> GetProfitReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<ProfitReportResultDto>("api/reports/profit?" + BuildReportQuery(query), cancellationToken);

    public Task<InventoryReportResultDto> GetInventoryReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<InventoryReportResultDto>("api/reports/inventory?" + BuildReportQuery(query), cancellationToken);

    public Task<LowStockReportResultDto> GetLowStockReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<LowStockReportResultDto>("api/reports/low-stock?" + BuildReportQuery(query), cancellationToken);

    public Task<ExpiryReportResultDto> GetExpiryReportAsync(ExpiryReportQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<ExpiryReportResultDto>("api/reports/expiry?" + BuildExpiryQuery(query), cancellationToken);

    public Task<MedicineSalesReportResultDto> GetMedicineSalesReportAsync(ReportFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<MedicineSalesReportResultDto>("api/reports/medicine-sales?" + BuildReportQuery(query), cancellationToken);

    internal static string BuildReportQuery(ReportFilterQuery query)
    {
        var builder = new StringBuilder(PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive));

        AppendDate(builder, "fromDate", query.FromDate);
        AppendDate(builder, "toDate", query.ToDate);

        if (query.MedicineId.HasValue)
        {
            builder.Append("&medicineId=").Append(query.MedicineId.Value);
        }

        if (query.CategoryId.HasValue)
        {
            builder.Append("&categoryId=").Append(query.CategoryId.Value);
        }

        if (query.SupplierId.HasValue)
        {
            builder.Append("&supplierId=").Append(query.SupplierId.Value);
        }

        if (query.PaymentMethod.HasValue)
        {
            builder.Append("&paymentMethod=").Append((int)query.PaymentMethod.Value);
        }

        return builder.ToString();
    }

    internal static string BuildExpiryQuery(ExpiryReportQuery query)
    {
        var builder = new StringBuilder(BuildReportQuery(query));
        builder.Append("&withinDays=").Append(query.WithinDays);
        builder.Append("&includeExpired=").Append(query.IncludeExpired ? "true" : "false");
        builder.Append("&includeExpiring=").Append(query.IncludeExpiring ? "true" : "false");
        return builder.ToString();
    }

    private static void AppendDate(StringBuilder builder, string name, DateOnly? date)
    {
        if (date.HasValue)
        {
            builder.Append('&').Append(name).Append('=').Append(Uri.EscapeDataString(date.Value.ToString("yyyy-MM-dd")));
        }
    }
}
