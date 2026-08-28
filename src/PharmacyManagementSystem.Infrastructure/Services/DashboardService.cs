using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly ILedgerMetricsService _ledgerMetricsService;

    public DashboardService(ApplicationDbContext context, ILedgerMetricsService ledgerMetricsService)
    {
        _context = context;
        _ledgerMetricsService = ledgerMetricsService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        DashboardQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var range = DashboardDateRangeHelper.Resolve(query, today);

        var totalMedicines = await _context.Medicines.AsNoTracking()
            .CountAsync(medicine => medicine.IsActive, cancellationToken);

        var totalCategories = await _context.Categories.AsNoTracking()
            .CountAsync(category => category.IsActive, cancellationToken);

        var totalSuppliers = await _context.Suppliers.AsNoTracking()
            .CountAsync(supplier => supplier.IsActive, cancellationToken);

        var totalCustomers = await _context.Customers.AsNoTracking()
            .CountAsync(customer => customer.IsActive, cancellationToken);

        var inventoryValue = includeFinancials
            ? await _context.MedicineBatches.AsNoTracking()
                .Where(batch => batch.IsActive && batch.RemainingQuantity > 0)
                .SumAsync(batch => batch.RemainingQuantity * batch.PurchasePrice, cancellationToken)
            : 0m;

        var periodSales = await SumSalesAsync(range.From, range.To, cancellationToken);
        var previousSales = await SumSalesAsync(range.PreviousFrom, range.PreviousTo, cancellationToken);

        var periodPurchases = includeFinancials
            ? await SumPurchasesAsync(range.From, range.To, cancellationToken)
            : 0m;
        var previousPurchases = includeFinancials
            ? await SumPurchasesAsync(range.PreviousFrom, range.PreviousTo, cancellationToken)
            : 0m;

        var periodProfit = includeFinancials
            ? await CalculateProfitAsync(range.From, range.To, cancellationToken)
            : 0m;
        var previousProfit = includeFinancials
            ? await CalculateProfitAsync(range.PreviousFrom, range.PreviousTo, cancellationToken)
            : 0m;

        var todaySales = await SumSalesAsync(today, today, cancellationToken);
        var todayPurchases = includeFinancials
            ? await SumPurchasesAsync(today, today, cancellationToken)
            : 0m;
        var todayProfit = includeFinancials
            ? await CalculateProfitAsync(today, today, cancellationToken)
            : 0m;

        var todayPayments = includeFinancials
            ? await SumTodayPaymentsAsync(today, cancellationToken)
            : 0m;
        var todayRefunds = includeFinancials
            ? await SumTodayRefundsAsync(today, cancellationToken)
            : 0m;

        var lowStockBaseQuery = BuildLowStockQuery(today);
        var lowStockCount = await lowStockBaseQuery.CountAsync(cancellationToken);
        var lowStockMedicines = await lowStockBaseQuery
            .OrderBy(entry => entry.SellableQuantity)
            .Take(query.AlertListLimit)
            .Select(entry => new StockSummaryDto
            {
                MedicineId = entry.Id,
                MedicineName = entry.Name,
                Barcode = entry.Barcode,
                TotalRemainingQuantity = entry.TotalRemainingQuantity,
                SellableQuantity = entry.SellableQuantity,
                ReorderLevel = entry.ReorderLevel,
                IsLowStock = true,
                BatchCount = entry.BatchCount
            })
            .ToListAsync(cancellationToken);

        var expiryAlerts = await BuildExpiryAlertsAsync(today, query.AlertListLimit, cancellationToken);

        var topSellingMedicines = await BuildTopMedicinesAsync(range.From, range.To, query.TopMedicinesLimit, includeFinancials, cancellationToken);

        var recentSales = await _context.Sales.AsNoTracking()
            .Where(sale => sale.SaleDate >= range.From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                && sale.SaleDate < range.To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))
            .OrderByDescending(sale => sale.SaleDate)
            .Take(query.RecentCount)
            .Select(sale => new SaleDto
            {
                Id = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                CustomerId = sale.CustomerId,
                CustomerName = sale.Customer.Name,
                SaleDate = sale.SaleDate,
                SubTotal = sale.SubTotal,
                Discount = sale.Discount,
                Tax = sale.Tax,
                TotalAmount = sale.TotalAmount,
                PaymentMethod = sale.PaymentMethod,
                PaymentStatus = sale.PaymentStatus,
                Notes = sale.Notes,
                CreatedAt = sale.CreatedAt,
                UpdatedAt = sale.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var recentPurchases = await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.PurchaseDate >= range.From && purchase.PurchaseDate <= range.To)
            .OrderByDescending(purchase => purchase.PurchaseDate)
            .Take(query.RecentCount)
            .Select(purchase => new PurchaseDto
            {
                Id = purchase.Id,
                InvoiceNumber = purchase.InvoiceNumber,
                SupplierId = purchase.SupplierId,
                SupplierName = purchase.Supplier.Name,
                PurchaseDate = purchase.PurchaseDate,
                SubTotal = purchase.SubTotal,
                Discount = purchase.Discount,
                TotalAmount = purchase.TotalAmount,
                PaymentStatus = purchase.PaymentStatus,
                Notes = purchase.Notes,
                CreatedAt = purchase.CreatedAt,
                UpdatedAt = purchase.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var trendChart = await BuildPeriodTrendChartAsync(
            range.From,
            range.To,
            includeFinancials,
            cancellationToken);
        var salesOverview = await BuildSalesOverviewAsync(range.From, range.To, cancellationToken);
        var profitAnalysis = includeFinancials
            ? await BuildProfitAnalysisAsync(range.From, range.To, cancellationToken)
            : [];

        var paymentSummary = includeFinancials
            ? await BuildPaymentSummaryAsync(range.From, range.To, cancellationToken)
            : null;

        var ledgerMetrics = includeFinancials
            ? await _ledgerMetricsService.GetDashboardMetricsAsync(cancellationToken)
            : new LedgerDashboardMetricsDto();

        return new DashboardSummaryDto
        {
            PeriodFrom = range.From,
            PeriodTo = range.To,
            DatePreset = query.DatePreset,
            ChartRange = query.ChartRange,
            IncludesFinancials = includeFinancials,
            TotalMedicines = totalMedicines,
            TotalCategories = totalCategories,
            TotalSuppliers = totalSuppliers,
            TotalCustomers = totalCustomers,
            TodaySales = todaySales,
            TodayPurchases = todayPurchases,
            TodayProfit = todayProfit,
            TodayPayments = todayPayments,
            TodayRefunds = todayRefunds,
            InventoryValue = inventoryValue,
            PeriodSales = BuildMetricCard(periodSales, previousSales),
            PeriodPurchases = BuildMetricCard(periodPurchases, previousPurchases),
            PeriodProfit = BuildMetricCard(periodProfit, previousProfit),
            LowStockCount = lowStockCount,
            ExpiringCount = expiryAlerts.ExpiringWithin30DaysCount,
            ExpiredCount = expiryAlerts.ExpiredCount,
            TrendChart = trendChart,
            SalesOverview = salesOverview,
            ProfitAnalysis = profitAnalysis,
            PaymentSummary = paymentSummary,
            LowStockMedicines = lowStockMedicines,
            ExpiryAlerts = expiryAlerts,
            ExpiringMedicines = expiryAlerts.ExpiringWithin30Days,
            ExpiredMedicines = expiryAlerts.Expired,
            TopSellingMedicines = topSellingMedicines,
            RecentSales = recentSales,
            RecentPurchases = recentPurchases,
            TotalCustomerOutstanding = ledgerMetrics.TotalCustomerOutstanding,
            TotalSupplierPayable = ledgerMetrics.TotalSupplierPayable,
            TodayCustomerPayments = ledgerMetrics.TodayCustomerPayments,
            TodaySupplierPayments = ledgerMetrics.TodaySupplierPayments
        };
    }

    public async Task<DashboardChartsDto> GetChartsAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);

        return new DashboardChartsDto
        {
            PeriodFrom = from,
            PeriodTo = to,
            IncludesFinancials = includeFinancials,
            SalesVsPurchases = await BuildPeriodTrendChartAsync(from, to, includeFinancials, cancellationToken),
            SalesTrend = await BuildSalesTrendAsync(from, to, cancellationToken),
            ProfitTrend = includeFinancials
                ? await BuildProfitTrendAsync(from, to, cancellationToken)
                : [],
            TopMedicines = await BuildTopMedicinesAsync(from, to, query.TopMedicinesLimit, includeFinancials, cancellationToken),
            PaymentMethods = includeFinancials
                ? await BuildPaymentSummaryAsync(from, to, cancellationToken)
                : null,
            InventoryStatus = await BuildInventoryStatusAsync(today, cancellationToken),
            ExpiryAnalysis = await BuildExpiryAnalysisAsync(today, cancellationToken)
        };
    }

    public async Task<IReadOnlyList<DashboardChartPointDto>> GetSalesVsPurchasesAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        return await BuildPeriodTrendChartAsync(from, to, includeFinancials, cancellationToken);
    }

    public async Task<IReadOnlyList<DashboardChartPointDto>> GetSalesTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        return await BuildSalesTrendAsync(from, to, cancellationToken);
    }

    public async Task<IReadOnlyList<DashboardChartPointDto>> GetPurchasesTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        var purchasesByDay = await ReportQueryHelper.ApplyPurchaseFilters(
                _context.Purchases.AsNoTracking(),
                new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue })
            .GroupBy(purchase => purchase.PurchaseDate)
            .Select(group => new { Date = group.Key, Total = group.Sum(purchase => purchase.TotalAmount) })
            .ToListAsync(cancellationToken);

        var lookup = purchasesByDay.ToDictionary(entry => entry.Date, entry => entry.Total);
        return BuildDailyPoints(from, to, date => lookup.GetValueOrDefault(date, 0m), (point, value) => point.Purchases = value);
    }

    public async Task<IReadOnlyList<DashboardChartPointDto>> GetProfitTrendAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        return await BuildProfitTrendAsync(from, to, cancellationToken);
    }

    public async Task<IReadOnlyList<TopSellingMedicineDto>> GetTopMedicinesAsync(
        DashboardDateRangeQuery query,
        bool includeFinancials,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        return await BuildTopMedicinesAsync(from, to, query.TopMedicinesLimit, includeFinancials, cancellationToken);
    }

    public async Task<DashboardPaymentSummaryDto> GetPaymentMethodsAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var (from, to) = DashboardDateRangeHelper.ResolvePeriod(query, today);
        return await BuildPaymentSummaryAsync(from, to, cancellationToken);
    }

    public Task<DashboardInventoryStatusDto> GetInventoryStatusAsync(CancellationToken cancellationToken = default) =>
        BuildInventoryStatusAsync(DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken);

    public Task<DashboardExpiryAnalysisDto> GetExpiryAnalysisAsync(CancellationToken cancellationToken = default) =>
        BuildExpiryAnalysisAsync(DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken);

    private IQueryable<LowStockProjection> BuildLowStockQuery(DateOnly today) =>
        _context.Medicines.AsNoTracking()
            .Where(medicine => medicine.IsActive)
            .Select(medicine => new LowStockProjection
            {
                Id = medicine.Id,
                Name = medicine.Name,
                Barcode = medicine.Barcode,
                ReorderLevel = medicine.ReorderLevel,
                TotalRemainingQuantity = medicine.Batches
                    .Where(batch => batch.IsActive)
                    .Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch =>
                        batch.IsActive &&
                        batch.ExpiryDate >= today &&
                        batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                BatchCount = medicine.Batches.Count(batch => batch.IsActive)
            })
            .Where(entry => entry.SellableQuantity <= entry.ReorderLevel);

    private async Task<decimal> SumSalesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var (fromUtc, toExclusiveUtc) = ReportQueryHelper.GetSaleDateRange(from, to);
        return await ApplyValidSales(_context.Sales.AsNoTracking())
            .Where(sale => sale.SaleDate >= fromUtc!.Value && sale.SaleDate < toExclusiveUtc!.Value)
            .SumAsync(sale => (decimal?)sale.TotalAmount, cancellationToken) ?? 0m;
    }

    private async Task<decimal> SumPurchasesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        await _context.Purchases.AsNoTracking()
            .Where(purchase => purchase.PurchaseDate >= from && purchase.PurchaseDate <= to)
            .SumAsync(purchase => (decimal?)purchase.TotalAmount, cancellationToken) ?? 0m;

    private async Task<decimal> SumTodayPaymentsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var (fromUtc, toExclusiveUtc) = ReportQueryHelper.GetSaleDateRange(today, today);
        var posPayments = await _context.Payments.AsNoTracking()
            .Where(payment =>
                payment.PaymentStatus == PaymentStatus.Paid &&
                payment.PaymentDate >= fromUtc!.Value &&
                payment.PaymentDate < toExclusiveUtc!.Value)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        var accountPayments = await _context.CustomerAccountPayments.AsNoTracking()
            .Where(payment => payment.PaymentDate >= fromUtc!.Value && payment.PaymentDate < toExclusiveUtc!.Value)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        return posPayments + accountPayments;
    }

    private async Task<decimal> SumTodayRefundsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var (fromUtc, toExclusiveUtc) = ReportQueryHelper.GetSaleDateRange(today, today);
        return await _context.SalesReturns.AsNoTracking()
            .Where(entry => entry.ReturnDate >= fromUtc!.Value && entry.ReturnDate < toExclusiveUtc!.Value)
            .SumAsync(entry => (decimal?)entry.TotalRefund, cancellationToken) ?? 0m;
    }

    private async Task<decimal> CalculateProfitAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var filter = new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = 1 };
        var salesProfit = await ApplyValidSaleItems(ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), filter))
            .SumAsync(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice), cancellationToken);

        var returnImpact = await ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), filter)
            .SumAsync(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice), cancellationToken);

        return salesProfit - returnImpact;
    }

    private async Task<List<DashboardChartPointDto>> BuildPeriodTrendChartAsync(
        DateOnly from,
        DateOnly to,
        bool includeFinancials,
        CancellationToken cancellationToken) =>
        to.DayNumber - from.DayNumber > 90
            ? await BuildMonthlyTrendChartAsync(from, to, includeFinancials, cancellationToken)
            : await BuildDailyTrendChartAsync(from, to, includeFinancials, cancellationToken);

    private async Task<List<DashboardChartPointDto>> BuildDailyTrendChartAsync(
        DateOnly from,
        DateOnly to,
        bool includeFinancials,
        CancellationToken cancellationToken)
    {
        var salesByDay = await ReportQueryHelper.ApplySaleFilters(
                ApplyValidSales(_context.Sales.AsNoTracking()),
                new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue })
            .GroupBy(sale => sale.SaleDate.Date)
            .Select(group => new { Date = group.Key, Total = group.Sum(sale => sale.TotalAmount) })
            .ToListAsync(cancellationToken);

        var purchasesByDay = includeFinancials
            ? await ReportQueryHelper.ApplyPurchaseFilters(
                    _context.Purchases.AsNoTracking(),
                    new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue })
                .GroupBy(purchase => purchase.PurchaseDate)
                .Select(group => new { Date = group.Key, Total = group.Sum(purchase => purchase.TotalAmount) })
                .ToListAsync(cancellationToken)
            : [];

        var profitByDay = includeFinancials
            ? await BuildDailyProfitLookupAsync(from, to, cancellationToken)
            : new Dictionary<DateOnly, decimal>();

        var salesLookup = salesByDay.ToDictionary(
            entry => DateOnly.FromDateTime(entry.Date),
            entry => entry.Total);
        var purchaseLookup = purchasesByDay.ToDictionary(entry => entry.Date, entry => entry.Total);

        return BuildDailyPoints(
            from,
            to,
            date => salesLookup.GetValueOrDefault(date, 0m),
            (point, value) => point.Sales = value,
            (point, date) =>
            {
                if (includeFinancials)
                {
                    point.Purchases = purchaseLookup.GetValueOrDefault(date, 0m);
                    point.Profit = profitByDay.GetValueOrDefault(date, 0m);
                }
            });
    }

    private async Task<List<DashboardChartPointDto>> BuildMonthlyTrendChartAsync(
        DateOnly from,
        DateOnly to,
        bool includeFinancials,
        CancellationToken cancellationToken)
    {
        var salesByMonth = await ReportQueryHelper.ApplySaleFilters(
                ApplyValidSales(_context.Sales.AsNoTracking()),
                new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue })
            .GroupBy(sale => new { sale.SaleDate.Year, sale.SaleDate.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Total = group.Sum(sale => sale.TotalAmount)
            })
            .ToListAsync(cancellationToken);

        var purchasesByMonth = includeFinancials
            ? await ReportQueryHelper.ApplyPurchaseFilters(
                    _context.Purchases.AsNoTracking(),
                    new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue })
                .GroupBy(purchase => new { purchase.PurchaseDate.Year, purchase.PurchaseDate.Month })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    Total = group.Sum(purchase => purchase.TotalAmount)
                })
                .ToListAsync(cancellationToken)
            : [];

        var profitByMonth = includeFinancials
            ? await BuildMonthlyProfitLookupAsync(from, to, cancellationToken)
            : new Dictionary<(int Year, int Month), decimal>();

        var points = new List<DashboardChartPointDto>();
        var cursor = new DateOnly(from.Year, from.Month, 1);
        var end = new DateOnly(to.Year, to.Month, 1);

        while (cursor <= end)
        {
            var sales = salesByMonth
                .FirstOrDefault(entry => entry.Year == cursor.Year && entry.Month == cursor.Month)?.Total ?? 0m;
            var purchases = purchasesByMonth
                .FirstOrDefault(entry => entry.Year == cursor.Year && entry.Month == cursor.Month)?.Total ?? 0m;
            var profit = includeFinancials
                ? profitByMonth.GetValueOrDefault((cursor.Year, cursor.Month), 0m)
                : 0m;

            points.Add(new DashboardChartPointDto
            {
                Label = cursor.ToString("MMM yyyy"),
                Sales = sales,
                Purchases = purchases,
                Profit = profit
            });

            cursor = cursor.AddMonths(1);
        }

        return points;
    }

    private async Task<Dictionary<(int Year, int Month), decimal>> BuildMonthlyProfitLookupAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue };

        var salesByMonth = await ApplyValidSaleItems(ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), filter))
            .GroupBy(item => new { item.Sale.SaleDate.Year, item.Sale.SaleDate.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Profit = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .ToListAsync(cancellationToken);

        var returnsByMonth = await ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), filter)
            .GroupBy(item => new { item.SalesReturn.ReturnDate.Year, item.SalesReturn.ReturnDate.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                Impact = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .ToListAsync(cancellationToken);

        var lookup = salesByMonth.ToDictionary(
            entry => (entry.Year, entry.Month),
            entry => entry.Profit);

        foreach (var entry in returnsByMonth)
        {
            var key = (entry.Year, entry.Month);
            lookup[key] = lookup.GetValueOrDefault(key, 0m) - entry.Impact;
        }

        return lookup;
    }

    private async Task<Dictionary<DateOnly, decimal>> BuildDailyProfitLookupAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue };

        var salesByDay = await ApplyValidSaleItems(ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), filter))
            .GroupBy(item => item.Sale.SaleDate.Date)
            .Select(group => new
            {
                Date = group.Key,
                Profit = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .ToListAsync(cancellationToken);

        var returnsByDay = await ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), filter)
            .GroupBy(item => item.SalesReturn.ReturnDate.Date)
            .Select(group => new
            {
                Date = group.Key,
                Impact = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .ToListAsync(cancellationToken);

        var lookup = salesByDay.ToDictionary(
            entry => DateOnly.FromDateTime(entry.Date),
            entry => entry.Profit);
        foreach (var entry in returnsByDay)
        {
            var date = DateOnly.FromDateTime(entry.Date);
            lookup[date] = lookup.GetValueOrDefault(date, 0m) - entry.Impact;
        }

        return lookup;
    }

    private async Task<DashboardSalesOverviewDto> BuildSalesOverviewAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var salesQuery = ReportQueryHelper.ApplySaleFilters(
            ApplyValidSales(_context.Sales.AsNoTracking()),
            new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue });

        var totalSales = await salesQuery.SumAsync(sale => (decimal?)sale.TotalAmount, cancellationToken) ?? 0m;
        var invoiceCount = await salesQuery.CountAsync(cancellationToken);

        var dailyRows = await salesQuery
            .GroupBy(sale => sale.SaleDate.Date)
            .Select(group => new { Date = group.Key, Sales = group.Sum(sale => sale.TotalAmount) })
            .OrderBy(entry => entry.Date)
            .ToListAsync(cancellationToken);

        var dailySales = dailyRows
            .Select(entry => new DashboardChartPointDto
            {
                Label = DateOnly.FromDateTime(entry.Date).ToString("dd MMM"),
                Sales = entry.Sales
            })
            .ToList();

        return new DashboardSalesOverviewDto
        {
            TotalSales = totalSales,
            InvoiceCount = invoiceCount,
            AverageInvoiceValue = invoiceCount > 0 ? Math.Round(totalSales / invoiceCount, 2) : 0m,
            DailySales = dailySales
        };
    }

    private async Task<List<DashboardChartPointDto>> BuildProfitAnalysisAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = int.MaxValue };

        var revenueByDay = await ApplyValidSaleItems(ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), filter))
            .GroupBy(item => item.Sale.SaleDate.Date)
            .Select(group => new
            {
                Date = group.Key,
                Revenue = group.Sum(item => item.LineTotal),
                Cost = group.Sum(item => item.Quantity * item.MedicineBatch.PurchasePrice)
            })
            .ToListAsync(cancellationToken);

        var returnsByDay = await ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), filter)
            .GroupBy(item => item.SalesReturn.ReturnDate.Date)
            .Select(group => new
            {
                Date = group.Key,
                RevenueImpact = group.Sum(item => item.LineTotal),
                CostImpact = group.Sum(item => item.Quantity * item.MedicineBatch.PurchasePrice)
            })
            .ToListAsync(cancellationToken);

        var salesLookup = revenueByDay.ToDictionary(
            entry => DateOnly.FromDateTime(entry.Date),
            entry => (entry.Revenue, entry.Cost));
        var returnLookup = returnsByDay.ToDictionary(
            entry => DateOnly.FromDateTime(entry.Date),
            entry => (entry.RevenueImpact, entry.CostImpact));

        var points = new List<DashboardChartPointDto>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var (revenue, cost) = salesLookup.GetValueOrDefault(date, (0m, 0m));
            if (returnLookup.TryGetValue(date, out var impact))
            {
                revenue -= impact.RevenueImpact;
                cost -= impact.CostImpact;
            }

            points.Add(new DashboardChartPointDto
            {
                Label = date.ToString("dd MMM"),
                Revenue = revenue,
                Cost = cost,
                Profit = revenue - cost
            });
        }

        return points;
    }

    private async Task<DashboardPaymentSummaryDto> BuildPaymentSummaryAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toExclusiveUtc) = ReportQueryHelper.GetSaleDateRange(from, to);

        var payments = await _context.Payments.AsNoTracking()
            .Where(payment =>
                payment.PaymentDate >= fromUtc!.Value &&
                payment.PaymentDate < toExclusiveUtc!.Value &&
                payment.PaymentStatus == PaymentStatus.Paid)
            .GroupBy(payment => payment.PaymentMethod)
            .Select(group => new { Method = group.Key, Total = group.Sum(payment => payment.Amount) })
            .ToListAsync(cancellationToken);

        var paid = payments.Sum(entry => entry.Total);

        var outstanding = await _context.Sales.AsNoTracking()
            .Where(sale =>
                sale.SaleDate >= fromUtc!.Value &&
                sale.SaleDate < toExclusiveUtc!.Value &&
                (sale.PaymentStatus == PaymentStatus.Unpaid || sale.PaymentStatus == PaymentStatus.PartiallyPaid))
            .SumAsync(sale => (decimal?)sale.TotalAmount, cancellationToken) ?? 0m;

        return new DashboardPaymentSummaryDto
        {
            Cash = payments.FirstOrDefault(entry => entry.Method == PaymentMethod.Cash)?.Total ?? 0m,
            Card = payments.FirstOrDefault(entry => entry.Method == PaymentMethod.Card)?.Total ?? 0m,
            BankTransfer = payments.FirstOrDefault(entry => entry.Method == PaymentMethod.BankTransfer)?.Total ?? 0m,
            Credit = payments.FirstOrDefault(entry => entry.Method == PaymentMethod.Credit)?.Total ?? 0m,
            Paid = paid,
            Outstanding = outstanding
        };
    }

    private async Task<DashboardExpiryAlertsDto> BuildExpiryAlertsAsync(
        DateOnly today,
        int limit,
        CancellationToken cancellationToken)
    {
        var batchesQuery = _context.MedicineBatches.AsNoTracking()
            .Where(batch => batch.RemainingQuantity > 0);

        async Task<List<BatchStockDto>> FetchAsync(DateOnly? minExpiry, DateOnly maxExpiry, bool expiredOnly)
        {
            var query = batchesQuery.AsQueryable();
            if (expiredOnly)
            {
                query = query.Where(batch => batch.ExpiryDate < today);
            }
            else
            {
                query = query.Where(batch =>
                    batch.IsActive &&
                    batch.ExpiryDate >= today &&
                    batch.ExpiryDate <= maxExpiry);
            }

            var rows = await query
                .OrderBy(batch => batch.ExpiryDate)
                .Take(limit)
                .Select(batch => new
                {
                    batch.Id,
                    batch.MedicineId,
                    MedicineName = batch.Medicine.Name,
                    batch.BatchNumber,
                    batch.ExpiryDate,
                    batch.Quantity,
                    batch.RemainingQuantity,
                    batch.PurchasePrice,
                    batch.SalePrice,
                    batch.IsActive
                })
                .ToListAsync(cancellationToken);

            return rows.Select(batch => new BatchStockDto
            {
                BatchId = batch.Id,
                MedicineId = batch.MedicineId,
                MedicineName = batch.MedicineName,
                BatchNumber = batch.BatchNumber,
                ExpiryDate = batch.ExpiryDate,
                Quantity = batch.Quantity,
                RemainingQuantity = batch.RemainingQuantity,
                PurchasePrice = batch.PurchasePrice,
                SalePrice = batch.SalePrice,
                IsExpired = batch.ExpiryDate < today,
                IsActive = batch.IsActive,
                DaysUntilExpiry = batch.ExpiryDate.DayNumber - today.DayNumber
            }).ToList();
        }

        var expiredCount = await batchesQuery.CountAsync(batch => batch.ExpiryDate < today, cancellationToken);
        var within30Count = await batchesQuery.CountAsync(batch =>
            batch.IsActive && batch.ExpiryDate >= today && batch.ExpiryDate <= today.AddDays(30), cancellationToken);
        var within60Count = await batchesQuery.CountAsync(batch =>
            batch.IsActive && batch.ExpiryDate >= today && batch.ExpiryDate <= today.AddDays(60), cancellationToken);
        var within90Count = await batchesQuery.CountAsync(batch =>
            batch.IsActive && batch.ExpiryDate >= today && batch.ExpiryDate <= today.AddDays(90), cancellationToken);

        return new DashboardExpiryAlertsDto
        {
            ExpiredCount = expiredCount,
            ExpiringWithin30DaysCount = within30Count,
            ExpiringWithin60DaysCount = within60Count,
            ExpiringWithin90DaysCount = within90Count,
            Expired = await FetchAsync(null, today, expiredOnly: true),
            ExpiringWithin30Days = await FetchAsync(today, today.AddDays(30), expiredOnly: false),
            ExpiringWithin60Days = await FetchAsync(today.AddDays(31), today.AddDays(60), expiredOnly: false),
            ExpiringWithin90Days = await FetchAsync(today.AddDays(61), today.AddDays(90), expiredOnly: false)
        };
    }

    private async Task<List<TopSellingMedicineDto>> BuildTopMedicinesAsync(
        DateOnly from,
        DateOnly to,
        int limit,
        bool includeFinancials,
        CancellationToken cancellationToken)
    {
        var filter = new ReportFilterQuery { FromDate = from, ToDate = to, Page = 1, PageSize = limit };

        return await ApplyValidSaleItems(ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), filter))
            .GroupBy(item => new { item.MedicineId, item.Medicine.Name, item.Medicine.Barcode })
            .Select(group => new TopSellingMedicineDto
            {
                MedicineId = group.Key.MedicineId,
                MedicineName = group.Key.Name,
                Barcode = group.Key.Barcode,
                TotalQuantitySold = group.Sum(item => item.Quantity),
                TotalRevenue = group.Sum(item => item.LineTotal),
                TotalProfit = includeFinancials
                    ? group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
                    : 0m
            })
            .OrderByDescending(entry => entry.TotalQuantitySold)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    private async Task<List<DashboardChartPointDto>> BuildSalesTrendAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var salesOverview = await BuildSalesOverviewAsync(from, to, cancellationToken);
        return salesOverview.DailySales.ToList();
    }

    private async Task<List<DashboardChartPointDto>> BuildProfitTrendAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken) =>
        await BuildProfitAnalysisAsync(from, to, cancellationToken);

    private async Task<DashboardInventoryStatusDto> BuildInventoryStatusAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var medicines = await _context.Medicines.AsNoTracking()
            .Where(medicine => medicine.IsActive)
            .Select(medicine => new
            {
                SellableQuantity = medicine.Batches
                    .Where(batch =>
                        batch.IsActive &&
                        batch.ExpiryDate >= today &&
                        batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                medicine.ReorderLevel
            })
            .ToListAsync(cancellationToken);

        var expiredBatches = await _context.MedicineBatches.AsNoTracking()
            .CountAsync(batch => batch.RemainingQuantity > 0 && batch.ExpiryDate < today, cancellationToken);

        return new DashboardInventoryStatusDto
        {
            OutOfStock = medicines.Count(entry => entry.SellableQuantity <= 0),
            LowStock = medicines.Count(entry =>
                entry.SellableQuantity > 0 && entry.SellableQuantity <= entry.ReorderLevel),
            NormalStock = medicines.Count(entry => entry.SellableQuantity > entry.ReorderLevel),
            ExpiredBatches = expiredBatches
        };
    }

    private async Task<DashboardExpiryAnalysisDto> BuildExpiryAnalysisAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var batchesQuery = _context.MedicineBatches.AsNoTracking()
            .Where(batch => batch.RemainingQuantity > 0);

        return new DashboardExpiryAnalysisDto
        {
            Expired = await batchesQuery.CountAsync(batch => batch.ExpiryDate < today, cancellationToken),
            ExpiringWithin30Days = await batchesQuery.CountAsync(batch =>
                batch.IsActive && batch.ExpiryDate >= today && batch.ExpiryDate <= today.AddDays(30), cancellationToken),
            ExpiringWithin60Days = await batchesQuery.CountAsync(batch =>
                batch.IsActive && batch.ExpiryDate >= today.AddDays(31) && batch.ExpiryDate <= today.AddDays(60), cancellationToken),
            ExpiringWithin90Days = await batchesQuery.CountAsync(batch =>
                batch.IsActive && batch.ExpiryDate >= today.AddDays(61) && batch.ExpiryDate <= today.AddDays(90), cancellationToken)
        };
    }

    private static List<DashboardChartPointDto> BuildDailyPoints(
        DateOnly from,
        DateOnly to,
        Func<DateOnly, decimal> primaryValueSelector,
        Action<DashboardChartPointDto, decimal> assignPrimary,
        Action<DashboardChartPointDto, DateOnly>? assignExtras = null)
    {
        var points = new List<DashboardChartPointDto>();
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var point = new DashboardChartPointDto
            {
                Label = date.ToString("dd MMM")
            };
            assignPrimary(point, primaryValueSelector(date));
            assignExtras?.Invoke(point, date);
            points.Add(point);
        }

        return points;
    }

    private static IQueryable<Sale> ApplyValidSales(IQueryable<Sale> query) =>
        query.Where(sale =>
            sale.PaymentStatus != PaymentStatus.Cancelled &&
            sale.PaymentStatus != PaymentStatus.Failed &&
            sale.PaymentStatus != PaymentStatus.Refunded);

    private static IQueryable<SaleItem> ApplyValidSaleItems(IQueryable<SaleItem> query) =>
        query.Where(item =>
            item.Sale.PaymentStatus != PaymentStatus.Cancelled &&
            item.Sale.PaymentStatus != PaymentStatus.Failed &&
            item.Sale.PaymentStatus != PaymentStatus.Refunded);

    private static DashboardMetricCardDto BuildMetricCard(decimal current, decimal previous) =>
        new()
        {
            CurrentValue = current,
            PreviousValue = previous,
            ChangePercent = DashboardDateRangeHelper.CalculateChangePercent(current, previous)
        };

    private static SaleDto MapSaleDto(Domain.Entities.Sale sale) =>
        new()
        {
            Id = sale.Id,
            InvoiceNumber = sale.InvoiceNumber,
            CustomerId = sale.CustomerId,
            CustomerName = sale.Customer.Name,
            SaleDate = sale.SaleDate,
            SubTotal = sale.SubTotal,
            Discount = sale.Discount,
            Tax = sale.Tax,
            TotalAmount = sale.TotalAmount,
            PaymentMethod = sale.PaymentMethod,
            PaymentStatus = sale.PaymentStatus,
            Notes = sale.Notes,
            CreatedAt = sale.CreatedAt,
            UpdatedAt = sale.UpdatedAt
        };

    private static PurchaseDto MapPurchaseDto(Domain.Entities.Purchase purchase) =>
        new()
        {
            Id = purchase.Id,
            InvoiceNumber = purchase.InvoiceNumber,
            SupplierId = purchase.SupplierId,
            SupplierName = purchase.Supplier.Name,
            PurchaseDate = purchase.PurchaseDate,
            SubTotal = purchase.SubTotal,
            Discount = purchase.Discount,
            TotalAmount = purchase.TotalAmount,
            PaymentStatus = purchase.PaymentStatus,
            Notes = purchase.Notes,
            CreatedAt = purchase.CreatedAt,
            UpdatedAt = purchase.UpdatedAt
        };

    private static BatchStockDto MapBatchDto(Domain.Entities.MedicineBatch batch, DateOnly today) =>
        new()
        {
            BatchId = batch.Id,
            MedicineId = batch.MedicineId,
            MedicineName = batch.Medicine.Name,
            BatchNumber = batch.BatchNumber,
            ExpiryDate = batch.ExpiryDate,
            Quantity = batch.Quantity,
            RemainingQuantity = batch.RemainingQuantity,
            PurchasePrice = batch.PurchasePrice,
            SalePrice = batch.SalePrice,
            IsExpired = batch.ExpiryDate < today,
            IsActive = batch.IsActive,
            DaysUntilExpiry = batch.ExpiryDate.DayNumber - today.DayNumber
        };

    private sealed class LowStockProjection
    {
        public Guid Id { get; init; }

        public string Name { get; init; } = string.Empty;

        public string Barcode { get; init; } = string.Empty;

        public int ReorderLevel { get; init; }

        public int TotalRemainingQuantity { get; init; }

        public int SellableQuantity { get; init; }

        public int BatchCount { get; init; }
    }
}
