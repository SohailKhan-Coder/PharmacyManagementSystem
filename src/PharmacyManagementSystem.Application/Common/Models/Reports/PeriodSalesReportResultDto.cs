using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class PeriodSalesReportLineDto
{
    public int Year { get; set; }

    public int? Month { get; set; }

    public int? Day { get; set; }

    public string PeriodLabel { get; set; } = string.Empty;

    public int TransactionCount { get; set; }

    public decimal TotalRevenue { get; set; }

    public decimal TotalDiscount { get; set; }

    public decimal TotalTax { get; set; }
}

public sealed class PeriodSalesReportResultDto
{
    public SalesPeriodGroupBy GroupBy { get; set; }

    public decimal GrandTotalRevenue { get; set; }

    public int GrandTotalTransactions { get; set; }

    public PagedResult<PeriodSalesReportLineDto> Periods { get; set; } = new();
}
