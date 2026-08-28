using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Common.Models.Sales;

namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardSummaryDto
{
    public DateOnly PeriodFrom { get; set; }

    public DateOnly PeriodTo { get; set; }

    public DashboardDatePreset DatePreset { get; set; }

    public DashboardChartRange ChartRange { get; set; }

    public bool IncludesFinancials { get; set; }

    public int TotalMedicines { get; set; }

    public int TotalCategories { get; set; }

    public int TotalSuppliers { get; set; }

    public int TotalCustomers { get; set; }

    public decimal TodaySales { get; set; }

    public decimal TodayPurchases { get; set; }

    public decimal TodayProfit { get; set; }

    public decimal InventoryValue { get; set; }

    public DashboardMetricCardDto PeriodSales { get; set; } = new();

    public DashboardMetricCardDto PeriodPurchases { get; set; } = new();

    public DashboardMetricCardDto PeriodProfit { get; set; } = new();

    public int LowStockCount { get; set; }

    public int ExpiringCount { get; set; }

    public int ExpiredCount { get; set; }

    public IReadOnlyList<DashboardChartPointDto> TrendChart { get; set; } = [];

    public DashboardSalesOverviewDto SalesOverview { get; set; } = new();

    public IReadOnlyList<DashboardChartPointDto> ProfitAnalysis { get; set; } = [];

    public DashboardPaymentSummaryDto? PaymentSummary { get; set; }

    public IReadOnlyList<StockSummaryDto> LowStockMedicines { get; set; } = [];

    public DashboardExpiryAlertsDto ExpiryAlerts { get; set; } = new();

    public IReadOnlyList<BatchStockDto> ExpiringMedicines { get; set; } = [];

    public IReadOnlyList<BatchStockDto> ExpiredMedicines { get; set; } = [];

    public IReadOnlyList<TopSellingMedicineDto> TopSellingMedicines { get; set; } = [];

    public IReadOnlyList<SaleDto> RecentSales { get; set; } = [];

    public IReadOnlyList<PurchaseDto> RecentPurchases { get; set; } = [];

    public decimal TotalCustomerOutstanding { get; set; }

    public decimal TotalSupplierPayable { get; set; }

    public decimal TodayCustomerPayments { get; set; }

    public decimal TodaySupplierPayments { get; set; }

    public decimal TodayPayments { get; set; }

    public decimal TodayRefunds { get; set; }
}
