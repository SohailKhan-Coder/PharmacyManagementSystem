using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ISupplierLedgerService
{
    Task RecordCreditPurchaseAsync(
        Guid supplierId,
        Guid purchaseId,
        string invoiceNumber,
        decimal totalAmount,
        PaymentStatus paymentStatus,
        DateTime entryDate,
        CancellationToken cancellationToken = default);

    Task RecordPurchaseReturnAsync(
        Guid supplierId,
        Guid purchaseReturnId,
        string returnNumber,
        decimal debitAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default);

    Task<SupplierPaymentDto> RecordPaymentAsync(
        Guid supplierId,
        RecordSupplierPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<decimal> GetCurrentBalanceAsync(Guid supplierId, CancellationToken cancellationToken = default);

    Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(
        Guid supplierId,
        LedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<AccountStatementDto> GetStatementAsync(
        Guid supplierId,
        LedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task EnsureOpeningBalanceEntryAsync(
        Guid supplierId,
        CancellationToken cancellationToken = default);
}

public interface ILedgerMetricsService
{
    Task<LedgerDashboardMetricsDto> GetDashboardMetricsAsync(CancellationToken cancellationToken = default);
}
