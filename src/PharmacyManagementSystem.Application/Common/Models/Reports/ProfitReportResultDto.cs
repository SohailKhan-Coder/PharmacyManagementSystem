using PharmacyManagementSystem.Application.Common.Models;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class ProfitReportLineDto
{
    public DateOnly PeriodDate { get; set; }

    public decimal Revenue { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal GrossProfit { get; set; }

    public decimal SalesReturnImpact { get; set; }

    public decimal NetProfit { get; set; }
}

public sealed class ProfitReportResultDto
{
    public decimal TotalRevenue { get; set; }

    public decimal TotalCostOfGoodsSold { get; set; }

    public decimal TotalGrossProfit { get; set; }

    public decimal TotalSalesReturnImpact { get; set; }

    public decimal TotalNetProfit { get; set; }

    public decimal ProfitMarginPercent { get; set; }

    public PagedResult<ProfitReportLineDto> Lines { get; set; } = new();
}
