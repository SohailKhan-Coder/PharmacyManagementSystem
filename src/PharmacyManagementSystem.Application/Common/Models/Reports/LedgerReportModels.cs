namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class OutstandingReportResultDto
{
    public decimal TotalOutstanding { get; set; }

    public PagedResult<OutstandingReportLineDto> Items { get; set; } = new();
}

public sealed class OutstandingReportLineDto
{
    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public decimal OpeningBalance { get; set; }

    public decimal CurrentBalance { get; set; }

    public DateTime? LastTransactionDate { get; set; }
}

public sealed class AccountPaymentReportResultDto
{
    public decimal TotalAmount { get; set; }

    public int TotalTransactions { get; set; }

    public PagedResult<AccountPaymentReportLineDto> Payments { get; set; } = new();
}

public sealed class AccountPaymentReportLineDto
{
    public Guid PaymentId { get; set; }

    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public string PaymentNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public DateTime PaymentDate { get; set; }

    public string? Notes { get; set; }
}

public sealed class LedgerReportResultDto
{
    public decimal TotalDebits { get; set; }

    public decimal TotalCredits { get; set; }

    public PagedResult<LedgerReportLineDto> Entries { get; set; } = new();
}

public sealed class LedgerReportLineDto
{
    public Guid EntryId { get; set; }

    public Guid PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    public string TransactionType { get; set; } = string.Empty;

    public string ReferenceNumber { get; set; } = string.Empty;

    public decimal Debit { get; set; }

    public decimal Credit { get; set; }

    public decimal BalanceAfter { get; set; }

    public DateTime EntryDate { get; set; }

    public string? Notes { get; set; }
}
