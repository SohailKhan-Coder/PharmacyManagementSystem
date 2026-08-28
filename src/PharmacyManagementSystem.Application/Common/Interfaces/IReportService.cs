using PharmacyManagementSystem.Application.Common.Models.Reports;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IReportService
{
    Task<SalesReportResultDto> GetSalesReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<PurchaseReportResultDto> GetPurchaseReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<ProfitReportResultDto> GetProfitReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<InventoryReportResultDto> GetInventoryReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<LowStockReportResultDto> GetLowStockReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<ExpiryReportResultDto> GetExpiryReportAsync(
        ExpiryReportQuery query,
        CancellationToken cancellationToken = default);

    Task<MedicineSalesReportResultDto> GetMedicineSalesReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<PeriodSalesReportResultDto> GetPeriodSalesReportAsync(
        PeriodSalesReportQuery query,
        CancellationToken cancellationToken = default);

    Task<OutstandingReportResultDto> GetCustomerOutstandingReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<OutstandingReportResultDto> GetSupplierOutstandingReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<AccountPaymentReportResultDto> GetCustomerPaymentReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<AccountPaymentReportResultDto> GetSupplierPaymentReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<LedgerReportResultDto> GetCustomerLedgerReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<LedgerReportResultDto> GetSupplierLedgerReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default);
}
