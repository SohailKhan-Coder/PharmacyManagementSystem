namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardSalesOverviewDto
{
    public decimal TotalSales { get; set; }

    public int InvoiceCount { get; set; }

    public decimal AverageInvoiceValue { get; set; }

    public IReadOnlyList<DashboardChartPointDto> DailySales { get; set; } = [];
}
