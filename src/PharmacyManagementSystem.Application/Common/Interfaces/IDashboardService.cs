using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        DashboardQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default);

    Task<DashboardChartsDto> GetChartsAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardChartPointDto>> GetSalesVsPurchasesAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardChartPointDto>> GetSalesTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardChartPointDto>> GetPurchasesTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DashboardChartPointDto>> GetProfitTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TopSellingMedicineDto>> GetTopMedicinesAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default);

    Task<DashboardPaymentSummaryDto> GetPaymentMethodsAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default);

    Task<DashboardInventoryStatusDto> GetInventoryStatusAsync(
        CancellationToken cancellationToken = default);

    Task<DashboardExpiryAnalysisDto> GetExpiryAnalysisAsync(
        CancellationToken cancellationToken = default);
}
