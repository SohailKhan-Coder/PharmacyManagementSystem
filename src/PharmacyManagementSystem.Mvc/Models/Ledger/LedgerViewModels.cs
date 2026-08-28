using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Customers;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Ledger;

public sealed class CustomerOutstandingListViewModel
{
    public PagedResult<OutstandingBalanceDto> Result { get; set; } = new();

    public string? Search { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool CanRecordPayment { get; set; }
}

public sealed class SupplierOutstandingListViewModel
{
    public PagedResult<OutstandingBalanceDto> Result { get; set; } = new();

    public string? Search { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool CanRecordPayment { get; set; }
}

public sealed class CustomerLedgerViewModel
{
    public CustomerDto Customer { get; set; } = null!;

    public decimal CurrentBalance { get; set; }

    public PagedResult<LedgerEntryDto> Ledger { get; set; } = new();

    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool CanRecordPayment { get; set; }
}

public sealed class SupplierLedgerViewModel
{
    public SupplierDto Supplier { get; set; } = null!;

    public decimal CurrentPayable { get; set; }

    public PagedResult<LedgerEntryDto> Ledger { get; set; } = new();

    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }

    public bool CanRecordPayment { get; set; }
}

public sealed class CustomerStatementViewModel
{
    public CustomerDto Customer { get; set; } = null!;

    public AccountStatementDto Statement { get; set; } = new();

    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public sealed class SupplierStatementViewModel
{
    public SupplierDto Supplier { get; set; } = null!;

    public AccountStatementDto Statement { get; set; } = new();

    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }

    public int Page { get; set; }

    public int PageSize { get; set; }
}

public sealed class ReceiveCustomerPaymentViewModel
{
    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public decimal OutstandingBalance { get; set; }

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }
}

public sealed class PaySupplierViewModel
{
    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public decimal PayableBalance { get; set; }

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public DateTime PaymentDate { get; set; }

    public string? TransactionReference { get; set; }

    public string? Notes { get; set; }

    public string? IdempotencyKey { get; set; }
}
