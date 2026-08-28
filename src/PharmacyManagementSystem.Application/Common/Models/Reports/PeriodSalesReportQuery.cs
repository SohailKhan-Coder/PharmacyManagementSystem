namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class PeriodSalesReportQuery : ReportFilterQuery
{
    public SalesPeriodGroupBy GroupBy { get; set; } = SalesPeriodGroupBy.Daily;
}
