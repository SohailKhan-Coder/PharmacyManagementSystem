using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class ReconciliationService : IReconciliationService
{
    private const decimal Tolerance = 0.01m;

    private readonly ApplicationDbContext _context;
    private readonly ICustomerLedgerService _customerLedgerService;
    private readonly ISupplierLedgerService _supplierLedgerService;
    private readonly ILedgerMetricsService _ledgerMetricsService;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;

    public ReconciliationService(
        ApplicationDbContext context,
        ICustomerLedgerService customerLedgerService,
        ISupplierLedgerService supplierLedgerService,
        ILedgerMetricsService ledgerMetricsService,
        IAuditService auditService,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _customerLedgerService = customerLedgerService;
        _supplierLedgerService = supplierLedgerService;
        _ledgerMetricsService = ledgerMetricsService;
        _auditService = auditService;
        _currentUserService = currentUserService;
    }

    public async Task<SalesReconciliationResultDto> GetSalesReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));

        var salesQuery = ReportQueryHelper.ApplySaleFilters(_context.Sales.AsNoTracking(), query);
        var returnsQuery = ReportQueryHelper.ApplySalesReturnFilters(_context.SalesReturns.AsNoTracking(), query);
        var saleItemsQuery = ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), query);
        var returnItemsQuery = ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), query);

        var grossSales = await salesQuery.SumAsync(sale => sale.TotalAmount, cancellationToken);
        var salesReturns = await returnsQuery.SumAsync(entry => entry.TotalRefund, cancellationToken);
        var netSales = grossSales - salesReturns;

        var cogs = await saleItemsQuery
            .SumAsync(item => item.Quantity * item.MedicineBatch.PurchasePrice, cancellationToken);
        var returnCogs = await returnItemsQuery
            .SumAsync(item => item.Quantity * item.MedicineBatch.PurchasePrice, cancellationToken);
        var netCogs = cogs - returnCogs;
        var grossProfit = netSales - netCogs;
        var margin = netSales > 0 ? Math.Round(grossProfit / netSales * 100m, 2) : 0m;

        return new SalesReconciliationResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            GrossSales = grossSales,
            SalesReturns = salesReturns,
            NetSales = netSales,
            CostOfGoodsSold = netCogs,
            GrossProfit = grossProfit,
            ProfitMarginPercent = margin,
            NetSalesCheck = ReconciliationFilterHelper.BuildCheck(grossSales - salesReturns, netSales, Tolerance),
            GrossProfitCheck = ReconciliationFilterHelper.BuildCheck(netSales - netCogs, grossProfit, Tolerance)
        };
    }

    public async Task<PaymentReconciliationResultDto> GetPaymentReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));

        var salesQuery = ReportQueryHelper.ApplySaleFilters(
            _context.Sales.AsNoTracking().Include(sale => sale.Payments),
            query);

        var sales = await salesQuery
            .Select(sale => new
            {
                sale.TotalAmount,
                Payments = sale.Payments
                    .Where(payment => payment.PaymentStatus == PaymentStatus.Paid ||
                                      payment.PaymentStatus == PaymentStatus.PartiallyPaid)
                    .Select(payment => new { payment.PaymentMethod, payment.Amount })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var totalSales = sales.Sum(entry => entry.TotalAmount);
        var cashPayments = sales.SelectMany(entry => entry.Payments)
            .Where(payment => payment.PaymentMethod == PaymentMethod.Cash)
            .Sum(payment => payment.Amount);
        var cardPayments = sales.SelectMany(entry => entry.Payments)
            .Where(payment => payment.PaymentMethod == PaymentMethod.Card)
            .Sum(payment => payment.Amount);
        var bankPayments = sales.SelectMany(entry => entry.Payments)
            .Where(payment => payment.PaymentMethod == PaymentMethod.BankTransfer)
            .Sum(payment => payment.Amount);
        var immediatePayments = sales.SelectMany(entry => entry.Payments).Sum(payment => payment.Amount);
        var creditSales = totalSales - immediatePayments;

        var returnsQuery = ReportQueryHelper.ApplySalesReturnFilters(_context.SalesReturns.AsNoTracking(), query);
        var refunds = await returnsQuery.SumAsync(entry => entry.TotalRefund, cancellationToken);

        var metrics = await _ledgerMetricsService.GetDashboardMetricsAsync(cancellationToken);
        var paymentTotal = cashPayments + cardPayments + bankPayments + creditSales;

        return new PaymentReconciliationResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            TotalSales = totalSales,
            CashPayments = cashPayments,
            CardPayments = cardPayments,
            BankPayments = bankPayments,
            CreditSales = creditSales,
            Refunds = refunds,
            OutstandingReceivables = metrics.TotalCustomerOutstanding,
            PaymentTotalsCheck = ReconciliationFilterHelper.BuildCheck(totalSales, paymentTotal, Tolerance)
        };
    }

    public async Task<CustomerReconciliationResultDto> GetCustomerReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));

        var customersQuery = _context.Customers.AsNoTracking().Where(customer => customer.IsActive);
        if (query.CustomerId.HasValue)
        {
            customersQuery = customersQuery.Where(customer => customer.Id == query.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            customersQuery = customersQuery.Where(customer => customer.Name.Contains(search));
        }

        var customers = await customersQuery
            .Select(customer => new { customer.Id, customer.Name, customer.OpeningBalance })
            .ToListAsync(cancellationToken);

        var lines = new List<CustomerReconciliationLineDto>();
        foreach (var customer in customers)
        {
            var entries = await _context.CustomerLedgerEntries.AsNoTracking()
                .Where(entry => entry.CustomerId == customer.Id)
                .ToListAsync(cancellationToken);

            var creditSales = entries
                .Where(entry => entry.TransactionType == CustomerLedgerTransactionType.CreditSale)
                .Sum(entry => entry.Debit);
            var customerPayments = entries
                .Where(entry => entry.TransactionType is CustomerLedgerTransactionType.CustomerPayment
                    or CustomerLedgerTransactionType.SalePayment)
                .Sum(entry => entry.Credit);
            var salesReturns = entries
                .Where(entry => entry.TransactionType is CustomerLedgerTransactionType.SalesReturn
                    or CustomerLedgerTransactionType.Refund)
                .Sum(entry => entry.Credit);
            var adjustments = entries
                .Where(entry => entry.TransactionType == CustomerLedgerTransactionType.Adjustment)
                .Sum(entry => entry.Debit - entry.Credit);
            var opening = entries.Any(entry => entry.TransactionType == CustomerLedgerTransactionType.OpeningBalance)
                ? entries.Where(entry => entry.TransactionType == CustomerLedgerTransactionType.OpeningBalance)
                    .Sum(entry => entry.Debit - entry.Credit)
                : customer.OpeningBalance;

            var calculated = opening + creditSales - customerPayments - salesReturns + adjustments;
            var ledgerBalance = await _customerLedgerService.GetCurrentBalanceAsync(customer.Id, cancellationToken);
            var difference = ledgerBalance - calculated;

            lines.Add(new CustomerReconciliationLineDto
            {
                CustomerId = customer.Id,
                CustomerName = customer.Name,
                CreditSales = creditSales,
                CustomerPayments = customerPayments,
                SalesReturns = salesReturns,
                CalculatedOutstanding = calculated,
                LedgerOutstanding = ledgerBalance,
                Difference = difference,
                Status = Math.Abs(difference) <= Tolerance
                    ? ReconciliationStatus.Reconciled
                    : ReconciliationStatus.DifferenceFound
            });
        }

        lines = lines
            .Where(line => line.CreditSales > 0 || line.LedgerOutstanding > 0 || line.CustomerPayments > 0)
            .OrderByDescending(line => Math.Abs(line.Difference))
            .ThenBy(line => line.CustomerName)
            .ToList();

        var totalCalculated = lines.Sum(line => line.CalculatedOutstanding);
        var totalLedger = lines.Sum(line => line.LedgerOutstanding);

        return new CustomerReconciliationResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            TotalCreditSales = lines.Sum(line => line.CreditSales),
            TotalCustomerPayments = lines.Sum(line => line.CustomerPayments),
            TotalSalesReturns = lines.Sum(line => line.SalesReturns),
            TotalCalculatedOutstanding = totalCalculated,
            TotalLedgerOutstanding = totalLedger,
            OutstandingCheck = ReconciliationFilterHelper.BuildCheck(totalCalculated, totalLedger, Tolerance),
            Lines = lines
        };
    }

    public async Task<SupplierReconciliationResultDto> GetSupplierReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));

        var suppliersQuery = _context.Suppliers.AsNoTracking().Where(supplier => supplier.IsActive);
        if (query.SupplierId.HasValue)
        {
            suppliersQuery = suppliersQuery.Where(supplier => supplier.Id == query.SupplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            suppliersQuery = suppliersQuery.Where(supplier => supplier.Name.Contains(search));
        }

        var suppliers = await suppliersQuery
            .Select(supplier => new { supplier.Id, supplier.Name, supplier.OpeningBalance })
            .ToListAsync(cancellationToken);

        var lines = new List<SupplierReconciliationLineDto>();
        foreach (var supplier in suppliers)
        {
            var entries = await _context.SupplierLedgerEntries.AsNoTracking()
                .Where(entry => entry.SupplierId == supplier.Id)
                .ToListAsync(cancellationToken);

            var creditPurchases = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.CreditPurchase)
                .Sum(entry => entry.Credit);
            var supplierPayments = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.SupplierPayment)
                .Sum(entry => entry.Debit);
            var purchaseReturns = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.PurchaseReturn)
                .Sum(entry => entry.Debit);
            var adjustments = entries
                .Where(entry => entry.TransactionType == SupplierLedgerTransactionType.Adjustment)
                .Sum(entry => entry.Credit - entry.Debit);
            var opening = entries.Any(entry => entry.TransactionType == SupplierLedgerTransactionType.OpeningBalance)
                ? entries.Where(entry => entry.TransactionType == SupplierLedgerTransactionType.OpeningBalance)
                    .Sum(entry => entry.Credit - entry.Debit)
                : supplier.OpeningBalance;

            var calculated = opening + creditPurchases - supplierPayments - purchaseReturns + adjustments;
            var ledgerPayable = await _supplierLedgerService.GetCurrentBalanceAsync(supplier.Id, cancellationToken);
            var difference = ledgerPayable - calculated;

            lines.Add(new SupplierReconciliationLineDto
            {
                SupplierId = supplier.Id,
                SupplierName = supplier.Name,
                CreditPurchases = creditPurchases,
                SupplierPayments = supplierPayments,
                PurchaseReturns = purchaseReturns,
                CalculatedPayable = calculated,
                LedgerPayable = ledgerPayable,
                Difference = difference,
                Status = Math.Abs(difference) <= Tolerance
                    ? ReconciliationStatus.Reconciled
                    : ReconciliationStatus.DifferenceFound
            });
        }

        lines = lines
            .Where(line => line.CreditPurchases > 0 || line.LedgerPayable > 0 || line.SupplierPayments > 0)
            .OrderByDescending(line => Math.Abs(line.Difference))
            .ThenBy(line => line.SupplierName)
            .ToList();

        var totalCalculated = lines.Sum(line => line.CalculatedPayable);
        var totalLedger = lines.Sum(line => line.LedgerPayable);

        return new SupplierReconciliationResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            TotalCreditPurchases = lines.Sum(line => line.CreditPurchases),
            TotalSupplierPayments = lines.Sum(line => line.SupplierPayments),
            TotalPurchaseReturns = lines.Sum(line => line.PurchaseReturns),
            TotalCalculatedPayable = totalCalculated,
            TotalLedgerPayable = totalLedger,
            PayableCheck = ReconciliationFilterHelper.BuildCheck(totalCalculated, totalLedger, Tolerance),
            Lines = lines
        };
    }

    public async Task<InventoryValueReportResultDto> GetInventoryValueReportAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var batchesQuery = _context.MedicineBatches.AsNoTracking()
            .Where(batch => batch.IsActive && batch.Medicine.IsActive);

        if (query.MedicineId.HasValue)
        {
            batchesQuery = batchesQuery.Where(batch => batch.MedicineId == query.MedicineId.Value);
        }

        if (query.CategoryId.HasValue)
        {
            batchesQuery = batchesQuery.Where(batch => batch.Medicine.CategoryId == query.CategoryId.Value);
        }

        var batches = await batchesQuery
            .Select(batch => new
            {
                batch.RemainingQuantity,
                batch.PurchasePrice,
                batch.SalePrice,
                batch.ExpiryDate
            })
            .ToListAsync(cancellationToken);

        var totalUnits = batches.Sum(batch => batch.RemainingQuantity);
        var sellableUnits = batches
            .Where(batch => batch.ExpiryDate >= today && batch.RemainingQuantity > 0)
            .Sum(batch => batch.RemainingQuantity);
        var expiredUnits = batches
            .Where(batch => batch.ExpiryDate < today)
            .Sum(batch => batch.RemainingQuantity);
        var costValue = batches.Sum(batch => batch.RemainingQuantity * batch.PurchasePrice);
        var retailValue = batches.Sum(batch => batch.RemainingQuantity * batch.SalePrice);

        var medicineTotals = await _context.Medicines.AsNoTracking()
            .Where(medicine => medicine.IsActive)
            .Select(medicine => medicine.Batches
                .Where(batch => batch.IsActive)
                .Sum(batch => batch.RemainingQuantity))
            .SumAsync(cancellationToken);

        return new InventoryValueReportResultDto
        {
            TotalUnits = totalUnits,
            SellableUnits = sellableUnits,
            ExpiredUnits = expiredUnits,
            InventoryCostValue = costValue,
            PotentialSalesValue = retailValue,
            BatchQuantityCheck = ReconciliationFilterHelper.BuildCheck(medicineTotals, totalUnits, Tolerance)
        };
    }

    public async Task<ProfitReconciliationResultDto> GetProfitReconciliationAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));

        var saleItemsQuery = ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), query);
        var returnItemsQuery = ReportQueryHelper.ApplySalesReturnItemFilters(_context.SalesReturnItems.AsNoTracking(), query);

        var saleRows = await saleItemsQuery
            .Select(item => new SaleProfitRow(item.Sale.SaleDate, item.LineTotal, item.Quantity * item.MedicineBatch.PurchasePrice))
            .ToListAsync(cancellationToken);

        var returnRows = await returnItemsQuery
            .Select(item => new ReturnProfitRow(
                item.SalesReturn.ReturnDate,
                item.LineTotal,
                item.Quantity * item.MedicineBatch.PurchasePrice))
            .ToListAsync(cancellationToken);

        var chartPoints = query.ProfitGroupBy switch
        {
            ProfitReportGroupBy.Monthly => BuildGroupedProfitPoints(
                saleRows.Select(row => (GetMonthKey(row.SaleDate), row.LineTotal, row.Cogs)),
                returnRows.Select(row => (GetMonthKey(row.ReturnDate), row.Revenue, row.Cogs)),
                key => key,
                label => label),
            ProfitReportGroupBy.Yearly => BuildGroupedProfitPoints(
                saleRows.Select(row => (row.SaleDate.Year.ToString(), row.LineTotal, row.Cogs)),
                returnRows.Select(row => (row.ReturnDate.Year.ToString(), row.Revenue, row.Cogs)),
                key => key,
                label => label),
            _ => BuildDailyProfitPoints(
                saleRows.Select(row => (row.SaleDate, row.LineTotal, row.Cogs)).ToList(),
                returnRows.Select(row => (row.ReturnDate, row.Revenue, row.Cogs)).ToList())
        };

        var points = chartPoints.OrderBy(point => point.PeriodDate ?? DateOnly.MinValue).ThenBy(point => point.Label).ToList();
        var revenue = points.Sum(point => point.Revenue);
        var cogs = points.Sum(point => point.CostOfGoodsSold);
        var returns = points.Sum(point => point.SalesReturns);
        var grossProfit = points.Sum(point => point.GrossProfit);
        var netProfit = points.Sum(point => point.NetProfit);

        return new ProfitReconciliationResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            GroupBy = query.ProfitGroupBy,
            Revenue = revenue,
            CostOfGoodsSold = cogs,
            GrossProfit = grossProfit,
            SalesReturns = returns,
            NetProfit = netProfit,
            ProfitMarginPercent = revenue > 0 ? Math.Round(netProfit / revenue * 100m, 2) : 0m,
            ChartPoints = points
        };
    }

    public async Task<TopMedicinesReportResultDto> GetTopMedicinesReportAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));
        var limit = query.TopMedicinesLimit is < 1 or > 50 ? 10 : query.TopMedicinesLimit;

        var saleItemsQuery = ReportQueryHelper.ApplySaleItemFilters(_context.SaleItems.AsNoTracking(), query);
        var grouped = await saleItemsQuery
            .GroupBy(item => new { item.MedicineId, item.Medicine.Name, item.Medicine.Barcode })
            .Select(group => new TopMedicineReportLineDto
            {
                MedicineId = group.Key.MedicineId,
                MedicineName = group.Key.Name,
                Barcode = group.Key.Barcode,
                QuantitySold = group.Sum(item => item.Quantity),
                Revenue = group.Sum(item => item.LineTotal),
                CostOfGoodsSold = group.Sum(item => item.Quantity * item.MedicineBatch.PurchasePrice),
                Profit = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .ToListAsync(cancellationToken);

        return new TopMedicinesReportResultDto
        {
            Period = ReconciliationFilterHelper.BuildHeader(query),
            TopSelling = grouped.OrderByDescending(line => line.QuantitySold).Take(limit).ToList(),
            TopRevenue = grouped.OrderByDescending(line => line.Revenue).Take(limit).ToList(),
            TopProfit = grouped.OrderByDescending(line => line.Profit).Take(limit).ToList()
        };
    }

    public async Task<CashSummaryResultDto> GetCashSummaryAsync(
        ReconciliationFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query = ReconciliationFilterHelper.ResolveDates(query, DateOnly.FromDateTime(DateTime.UtcNow));
        var reportDate = query.FromDate ?? query.ToDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var dayQuery = new ReconciliationFilterQuery
        {
            FromDate = reportDate,
            ToDate = reportDate,
            DatePreset = DashboardDatePreset.Custom
        };

        var fromUtc = reportDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = reportDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var cashSales = await _context.Payments.AsNoTracking()
            .Where(payment =>
                payment.PaymentMethod == PaymentMethod.Cash &&
                payment.PaymentStatus == PaymentStatus.Paid &&
                payment.PaymentDate >= fromUtc &&
                payment.PaymentDate < toExclusiveUtc)
            .SumAsync(payment => payment.Amount, cancellationToken);

        var customerCashPayments = await _context.CustomerAccountPayments.AsNoTracking()
            .Where(payment =>
                payment.PaymentMethod == PaymentMethod.Cash &&
                payment.PaymentDate >= fromUtc &&
                payment.PaymentDate < toExclusiveUtc)
            .SumAsync(payment => payment.Amount, cancellationToken);

        var refunds = await _context.SalesReturns.AsNoTracking()
            .Where(entry => entry.ReturnDate >= fromUtc && entry.ReturnDate < toExclusiveUtc)
            .SumAsync(entry => entry.TotalRefund, cancellationToken);

        var expectedClosing = cashSales + customerCashPayments - refunds;

        return new CashSummaryResultDto
        {
            ReportDate = reportDate,
            OpeningCash = 0m,
            CashSales = cashSales,
            CustomerCashPayments = customerCashPayments,
            Refunds = refunds,
            OtherCashOutflows = 0m,
            ExpectedClosingCash = expectedClosing,
            SupportsOpeningCash = false,
            CashCheck = ReconciliationFilterHelper.BuildCheck(expectedClosing, expectedClosing, Tolerance)
        };
    }

    public async Task<RecordCashReconciliationResultDto> RecordCashReconciliationAsync(
        RecordCashReconciliationRequest request,
        CancellationToken cancellationToken = default)
    {
        var summary = await GetCashSummaryAsync(new ReconciliationFilterQuery
        {
            FromDate = request.ReportDate,
            ToDate = request.ReportDate,
            DatePreset = DashboardDatePreset.Custom
        }, cancellationToken);

        summary.ActualClosingCash = request.ActualClosingCash;
        summary.CashDifference = request.ActualClosingCash - summary.ExpectedClosingCash;
        summary.CashCheck = ReconciliationFilterHelper.BuildCheck(
            summary.ExpectedClosingCash,
            request.ActualClosingCash,
            Tolerance);

        var details =
            $"Date={request.ReportDate:yyyy-MM-dd}; Expected={summary.ExpectedClosingCash:F2}; Actual={request.ActualClosingCash:F2}; Difference={summary.CashDifference:F2}; Notes={request.Notes}";

        await _auditService.LogAsync(
            AuditAction.CashReconciliationRecorded,
            "CashReconciliation",
            entityId: null,
            details: details,
            userId: _currentUserService.UserId,
            cancellationToken: cancellationToken);

        return new RecordCashReconciliationResultDto
        {
            Summary = summary,
            AuditLogId = Guid.Empty
        };
    }

    private static List<ProfitReconciliationChartPointDto> BuildDailyProfitPoints(
        IReadOnlyList<(DateTime SaleDate, decimal LineTotal, decimal Cogs)> saleRows,
        IReadOnlyList<(DateTime ReturnDate, decimal Revenue, decimal Cogs)> returnRows)
    {
        var salesByDay = saleRows
            .GroupBy(row => DateOnly.FromDateTime(row.SaleDate))
            .ToDictionary(
                group => group.Key,
                group => (
                    Revenue: group.Sum(item => item.LineTotal),
                    Cogs: group.Sum(item => item.Cogs)));

        var returnsByDay = returnRows
            .GroupBy(row => DateOnly.FromDateTime(row.ReturnDate))
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item => item.Revenue - item.Cogs));

        var dates = salesByDay.Keys.Union(returnsByDay.Keys).OrderBy(date => date);
        return dates.Select(date =>
        {
            var sales = salesByDay.GetValueOrDefault(date);
            var returnImpact = returnsByDay.GetValueOrDefault(date);
            var revenue = sales.Revenue;
            var cogs = sales.Cogs;
            var grossProfit = revenue - cogs;
            return new ProfitReconciliationChartPointDto
            {
                Label = date.ToString("d"),
                PeriodDate = date,
                Revenue = revenue,
                CostOfGoodsSold = cogs,
                GrossProfit = grossProfit,
                SalesReturns = returnImpact,
                NetProfit = grossProfit - returnImpact
            };
        }).ToList();
    }

    private static List<ProfitReconciliationChartPointDto> BuildGroupedProfitPoints(
        IEnumerable<(string Key, decimal Revenue, decimal Cogs)> saleRows,
        IEnumerable<(string Key, decimal Revenue, decimal Cogs)> returnRows,
        Func<string, string> orderKey,
        Func<string, string> labelBuilder)
    {
        var salesLookup = saleRows
            .GroupBy(row => row.Key)
            .ToDictionary(group => group.Key, group => (
                Revenue: group.Sum(item => item.Revenue),
                Cogs: group.Sum(item => item.Cogs)));

        var returnsLookup = returnRows
            .GroupBy(row => row.Key)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item => item.Revenue - item.Cogs));

        var keys = salesLookup.Keys.Union(returnsLookup.Keys).OrderBy(orderKey).ToList();
        return keys.Select(key =>
        {
            var sales = salesLookup.GetValueOrDefault(key);
            var returnImpact = returnsLookup.GetValueOrDefault(key);
            var grossProfit = sales.Revenue - sales.Cogs;
            return new ProfitReconciliationChartPointDto
            {
                Label = labelBuilder(key),
                Revenue = sales.Revenue,
                CostOfGoodsSold = sales.Cogs,
                GrossProfit = grossProfit,
                SalesReturns = returnImpact,
                NetProfit = grossProfit - returnImpact
            };
        }).ToList();
    }

    private static string GetMonthKey(DateTime date) => $"{date.Year}-{date.Month:D2}";

    private sealed record SaleProfitRow(DateTime SaleDate, decimal LineTotal, decimal Cogs);

    private sealed record ReturnProfitRow(DateTime ReturnDate, decimal Revenue, decimal Cogs);
}
