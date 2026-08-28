using PharmacyManagementSystem.Application.Common.Models.Reports;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IReconciliationService
{
    Task<SalesReconciliationResultDto> GetSalesReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<PaymentReconciliationResultDto> GetPaymentReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<CustomerReconciliationResultDto> GetCustomerReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<SupplierReconciliationResultDto> GetSupplierReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<InventoryValueReportResultDto> GetInventoryValueReportAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<ProfitReconciliationResultDto> GetProfitReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<TopMedicinesReportResultDto> GetTopMedicinesReportAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<CashSummaryResultDto> GetCashSummaryAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default);

    Task<RecordCashReconciliationResultDto> RecordCashReconciliationAsync(
        RecordCashReconciliationRequest request,
        CancellationToken cancellationToken = default);
}
