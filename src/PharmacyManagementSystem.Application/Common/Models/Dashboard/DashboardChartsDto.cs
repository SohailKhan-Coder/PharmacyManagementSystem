namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardChartsDto
{
    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public bool IncludesFinancials { get; set; }

    public IReadOnlyList<DashboardChartPointDto> SalesVsPurchases { get; set; } = [];

    public IReadOnlyList<DashboardChartPointDto> SalesTrend { get; set; } = [];

    public IReadOnlyList<DashboardChartPointDto> ProfitTrend { get; set; } = [];

    public IReadOnlyList<TopSellingMedicineDto> TopMedicines { get; set; } = [];

    public DashboardPaymentSummaryDto? PaymentMethods { get; set; }

    public DashboardInventoryStatusDto InventoryStatus { get; set; } = new();

    public DashboardExpiryAnalysisDto ExpiryAnalysis { get; set; } = new();
}
