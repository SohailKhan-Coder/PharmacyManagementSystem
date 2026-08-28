using PharmacyManagementSystem.Application.Common.Models.Dashboard;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public enum ReconciliationStatus
{
    Reconciled = 0,
    DifferenceFound = 1
}

public enum ProfitReportGroupBy
{
    Daily = 0,
    Monthly = 1,
    Yearly = 2
}

public sealed class ReconciliationFilterQuery : ReportFilterQuery
{
    public DashboardDatePreset DatePreset { get; set; } = DashboardDatePreset.Today;

    public ProfitReportGroupBy ProfitGroupBy { get; set; } = ProfitReportGroupBy.Daily;

    public int TopMedicinesLimit { get; set; } = 10;
}

public sealed class ReconciliationAmountDto
{
    public decimal Expected { get; set; }

    public decimal Actual { get; set; }

    public decimal Difference { get; set; }

    public ReconciliationStatus Status { get; set; }

    public bool IsReconciled => Status == ReconciliationStatus.Reconciled;
}

public sealed class ReconciliationReportHeaderDto
{
    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public DashboardDatePreset DatePreset { get; set; }
}

public sealed class SalesReconciliationResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public decimal GrossSales { get; set; }

    public decimal SalesReturns { get; set; }

    public decimal NetSales { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal GrossProfit { get; set; }

    public decimal ProfitMarginPercent { get; set; }

    public ReconciliationAmountDto NetSalesCheck { get; set; } = new();

    public ReconciliationAmountDto GrossProfitCheck { get; set; } = new();
}

public sealed class PaymentReconciliationResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public decimal TotalSales { get; set; }

    public decimal CashPayments { get; set; }

    public decimal CardPayments { get; set; }

    public decimal BankPayments { get; set; }

    public decimal CreditSales { get; set; }

    public decimal Refunds { get; set; }

    public decimal OutstandingReceivables { get; set; }

    public ReconciliationAmountDto PaymentTotalsCheck { get; set; } = new();
}

public sealed class CustomerReconciliationLineDto
{
    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public decimal CreditSales { get; set; }

    public decimal CustomerPayments { get; set; }

    public decimal SalesReturns { get; set; }

    public decimal CalculatedOutstanding { get; set; }

    public decimal LedgerOutstanding { get; set; }

    public decimal Difference { get; set; }

    public ReconciliationStatus Status { get; set; }
}

public sealed class CustomerReconciliationResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public decimal TotalCreditSales { get; set; }

    public decimal TotalCustomerPayments { get; set; }

    public decimal TotalSalesReturns { get; set; }

    public decimal TotalCalculatedOutstanding { get; set; }

    public decimal TotalLedgerOutstanding { get; set; }

    public ReconciliationAmountDto OutstandingCheck { get; set; } = new();

    public IReadOnlyList<CustomerReconciliationLineDto> Lines { get; set; } = [];
}

public sealed class SupplierReconciliationLineDto
{
    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public decimal CreditPurchases { get; set; }

    public decimal SupplierPayments { get; set; }

    public decimal PurchaseReturns { get; set; }

    public decimal CalculatedPayable { get; set; }

    public decimal LedgerPayable { get; set; }

    public decimal Difference { get; set; }

    public ReconciliationStatus Status { get; set; }
}

public sealed class SupplierReconciliationResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public decimal TotalCreditPurchases { get; set; }

    public decimal TotalSupplierPayments { get; set; }

    public decimal TotalPurchaseReturns { get; set; }

    public decimal TotalCalculatedPayable { get; set; }

    public decimal TotalLedgerPayable { get; set; }

    public ReconciliationAmountDto PayableCheck { get; set; } = new();

    public IReadOnlyList<SupplierReconciliationLineDto> Lines { get; set; } = [];
}

public sealed class InventoryValueReportResultDto
{
    public int TotalUnits { get; set; }

    public int SellableUnits { get; set; }

    public int ExpiredUnits { get; set; }

    public decimal InventoryCostValue { get; set; }

    public decimal PotentialSalesValue { get; set; }

    public ReconciliationAmountDto BatchQuantityCheck { get; set; } = new();
}

public sealed class ProfitReconciliationChartPointDto
{
    public string Label { get; set; } = string.Empty;

    public DateOnly? PeriodDate { get; set; }

    public decimal Revenue { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal GrossProfit { get; set; }

    public decimal SalesReturns { get; set; }

    public decimal NetProfit { get; set; }
}

public sealed class ProfitReconciliationResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public ProfitReportGroupBy GroupBy { get; set; }

    public decimal Revenue { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal GrossProfit { get; set; }

    public decimal SalesReturns { get; set; }

    public decimal NetProfit { get; set; }

    public decimal ProfitMarginPercent { get; set; }

    public IReadOnlyList<ProfitReconciliationChartPointDto> ChartPoints { get; set; } = [];
}

public sealed class TopMedicineReportLineDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public int QuantitySold { get; set; }

    public decimal Revenue { get; set; }

    public decimal CostOfGoodsSold { get; set; }

    public decimal Profit { get; set; }
}

public sealed class TopMedicinesReportResultDto
{
    public ReconciliationReportHeaderDto Period { get; set; } = new();

    public IReadOnlyList<TopMedicineReportLineDto> TopSelling { get; set; } = [];

    public IReadOnlyList<TopMedicineReportLineDto> TopRevenue { get; set; } = [];

    public IReadOnlyList<TopMedicineReportLineDto> TopProfit { get; set; } = [];
}

public sealed class CashSummaryResultDto
{
    public DateOnly ReportDate { get; set; }

    public decimal OpeningCash { get; set; }

    public decimal CashSales { get; set; }

    public decimal CustomerCashPayments { get; set; }

    public decimal Refunds { get; set; }

    public decimal OtherCashOutflows { get; set; }

    public decimal ExpectedClosingCash { get; set; }

    public decimal? ActualClosingCash { get; set; }

    public decimal? CashDifference { get; set; }

    public ReconciliationAmountDto CashCheck { get; set; } = new();

    public bool SupportsOpeningCash { get; set; }
}

public sealed class RecordCashReconciliationRequest
{
    public DateOnly ReportDate { get; set; }

    public decimal ActualClosingCash { get; set; }

    public string? Notes { get; set; }
}

public sealed class RecordCashReconciliationResultDto
{
    public CashSummaryResultDto Summary { get; set; } = new();

    public Guid AuditLogId { get; set; }
}
