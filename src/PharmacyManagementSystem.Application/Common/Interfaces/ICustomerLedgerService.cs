using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface ICustomerLedgerService
{
    Task RecordCreditSaleAsync(
        Guid customerId,
        Guid saleId,
        Guid salePaymentId,
        string invoiceNumber,
        decimal totalAmount,
        decimal amountReceivedAtSale,
        DateTime entryDate,
        CancellationToken cancellationToken = default);

    Task RecordSalesReturnAsync(
        Guid customerId,
        Guid salesReturnId,
        string returnNumber,
        decimal creditAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default);

    Task RecordRefundAsync(
        Guid customerId,
        Guid paymentId,
        string referenceNumber,
        decimal creditAmount,
        DateTime entryDate,
        CancellationToken cancellationToken = default);

    Task<CustomerPaymentDto> RecordPaymentAsync(
        Guid customerId,
        RecordCustomerPaymentRequest request,
        CancellationToken cancellationToken = default);

    Task<decimal> GetCurrentBalanceAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<PagedResult<LedgerEntryDto>> GetLedgerAsync(
        Guid customerId,
        LedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<AccountStatementDto> GetStatementAsync(
        Guid customerId,
        LedgerQuery query,
        CancellationToken cancellationToken = default);

    Task<PagedResult<OutstandingBalanceDto>> GetOutstandingAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default);

    Task EnsureOpeningBalanceEntryAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);
}
