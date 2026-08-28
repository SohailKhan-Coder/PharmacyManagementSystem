using System.Text;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IReconciliationApiService
{
    Task<SalesReconciliationResultDto> GetSalesReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<PaymentReconciliationResultDto> GetPaymentReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<CustomerReconciliationResultDto> GetCustomerReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<SupplierReconciliationResultDto> GetSupplierReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<InventoryValueReportResultDto> GetInventoryValueReportAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<ProfitReconciliationResultDto> GetProfitAnalysisAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<TopMedicinesReportResultDto> GetTopMedicinesReportAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<CashSummaryResultDto> GetCashSummaryAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default);

    Task<RecordCashReconciliationResultDto> RecordCashReconciliationAsync(RecordCashReconciliationRequest request, CancellationToken cancellationToken = default);
}

public sealed class ReconciliationApiService : IReconciliationApiService
{
    private readonly PharmacyApiHttpClient _api;

    public ReconciliationApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<SalesReconciliationResultDto> GetSalesReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SalesReconciliationResultDto>("api/reports/sales-reconciliation?" + BuildQuery(query), cancellationToken);

    public Task<PaymentReconciliationResultDto> GetPaymentReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PaymentReconciliationResultDto>("api/reports/payment-reconciliation?" + BuildQuery(query), cancellationToken);

    public Task<CustomerReconciliationResultDto> GetCustomerReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<CustomerReconciliationResultDto>("api/reports/customer-reconciliation?" + BuildQuery(query), cancellationToken);

    public Task<SupplierReconciliationResultDto> GetSupplierReconciliationAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<SupplierReconciliationResultDto>("api/reports/supplier-reconciliation?" + BuildQuery(query), cancellationToken);

    public Task<InventoryValueReportResultDto> GetInventoryValueReportAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<InventoryValueReportResultDto>("api/reports/inventory-value?" + BuildQuery(query), cancellationToken);

    public Task<ProfitReconciliationResultDto> GetProfitAnalysisAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<ProfitReconciliationResultDto>("api/reports/profit-analysis?" + BuildQuery(query), cancellationToken);

    public Task<TopMedicinesReportResultDto> GetTopMedicinesReportAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<TopMedicinesReportResultDto>("api/reports/top-medicines?" + BuildQuery(query), cancellationToken);

    public Task<CashSummaryResultDto> GetCashSummaryAsync(ReconciliationFilterQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<CashSummaryResultDto>("api/reports/cash-summary?" + BuildQuery(query), cancellationToken);

    public Task<RecordCashReconciliationResultDto> RecordCashReconciliationAsync(RecordCashReconciliationRequest request, CancellationToken cancellationToken = default) =>
        _api.PostAsync<RecordCashReconciliationResultDto>("api/reports/cash-summary/reconcile", request, cancellationToken);

    internal static string BuildQuery(ReconciliationFilterQuery query)
    {
        var builder = new StringBuilder(ReportApiService.BuildReportQuery(query));
        builder.Append("&datePreset=").Append((int)query.DatePreset);

        if (query.CustomerId.HasValue)
        {
            builder.Append("&customerId=").Append(query.CustomerId.Value);
        }

        if (query.UserId.HasValue)
        {
            builder.Append("&userId=").Append(query.UserId.Value);
        }

        builder.Append("&profitGroupBy=").Append((int)query.ProfitGroupBy);
        builder.Append("&topMedicinesLimit=").Append(query.TopMedicinesLimit);
        return builder.ToString();
    }
}
