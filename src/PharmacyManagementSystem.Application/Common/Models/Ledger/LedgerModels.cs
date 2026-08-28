namespace PharmacyManagementSystem.Application.Common.Models.Ledger;

using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Domain.Enums;

public sealed class LedgerEntryDto
{
    public Guid Id { get; set; }

    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public string TransactionType { get; set; } = string.Empty;

    public string ReferenceNumber { get; set; } = string.Empty;

    public Guid? ReferenceId { get; set; }

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }

    public decimal BalanceAfter { get; set; }

    public DateTime EntryDate { get; set; }

    public string? CreatedByUserName { get; set; }

    public string? Notes { get; set; }
}

public sealed class LedgerQuery : PaginationQuery
{
    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }
}

public sealed class AccountStatementDto
{
    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public decimal OpeningBalance { get; set; }

    public decimal TotalDebits { get; set; }

    public decimal TotalCredits { get; set; }

    public decimal ClosingBalance { get; set; }

    public decimal TotalSalesOrPurchases { get; set; }

    public decimal TotalPayments { get; set; }

    public decimal TotalReturns { get; set; }

    public decimal TotalAdjustments { get; set; }

    public PagedResult<LedgerEntryDto> Entries { get; set; } = new();
}

public sealed class RecordCustomerPaymentRequest
{
    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }
}

public sealed class RecordSupplierPaymentRequest
{
    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }
}

public sealed class CustomerPaymentDto
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public decimal OutstandingAfterPayment { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class SupplierPaymentDto
{
    public Guid Id { get; set; }

    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public decimal PayableAfterPayment { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class OutstandingBalanceDto
{
    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public decimal OpeningBalance { get; set; }

    public decimal CurrentBalance { get; set; }

    public DateTime? LastTransactionDate { get; set; }
}

public sealed class LedgerDashboardMetricsDto
{
    public decimal TotalCustomerOutstanding { get; set; }

    public decimal TotalSupplierPayable { get; set; }

    public decimal TodayCustomerPayments { get; set; }

    public decimal TodaySupplierPayments { get; set; }
}
