using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;
    private readonly ICustomerLedgerService _customerLedgerService;
    private readonly ISupplierLedgerService _supplierLedgerService;

    public ReportService(
        ApplicationDbContext context,
        ICustomerLedgerService customerLedgerService,
        ISupplierLedgerService supplierLedgerService)
    {
        _context = context;
        _customerLedgerService = customerLedgerService;
        _supplierLedgerService = supplierLedgerService;
    }

    public async Task<SalesReportResultDto> GetSalesReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var salesQuery = ReportQueryHelper.ApplySaleFilters(
            _context.Sales.AsNoTracking().Include(sale => sale.Customer),
            query);

        var totals = await salesQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                TotalRevenue = group.Sum(sale => sale.TotalAmount),
                TotalDiscount = group.Sum(sale => sale.Discount),
                TotalTax = group.Sum(sale => sale.Tax),
                TotalTransactions = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var orderedQuery = salesQuery
            .OrderByDescending(sale => sale.SaleDate)
            .Select(sale => new SalesReportLineDto
            {
                SaleId = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                CustomerName = sale.Customer.Name,
                SaleDate = sale.SaleDate,
                SubTotal = sale.SubTotal,
                Discount = sale.Discount,
                Tax = sale.Tax,
                TotalAmount = sale.TotalAmount,
                PaymentMethod = sale.PaymentMethod,
                PaymentStatus = sale.PaymentStatus
            });

        var paged = await orderedQuery.ToPagedResultAsync(query, cancellationToken);

        return new SalesReportResultDto
        {
            TotalRevenue = totals?.TotalRevenue ?? 0m,
            TotalDiscount = totals?.TotalDiscount ?? 0m,
            TotalTax = totals?.TotalTax ?? 0m,
            TotalTransactions = totals?.TotalTransactions ?? 0,
            Sales = paged
        };
    }

    public async Task<PurchaseReportResultDto> GetPurchaseReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var purchasesQuery = ReportQueryHelper.ApplyPurchaseFilters(
            _context.Purchases.AsNoTracking().Include(purchase => purchase.Supplier),
            query);

        var totals = await purchasesQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                TotalAmount = group.Sum(purchase => purchase.TotalAmount),
                TotalDiscount = group.Sum(purchase => purchase.Discount),
                TotalTransactions = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var orderedQuery = purchasesQuery
            .OrderByDescending(purchase => purchase.PurchaseDate)
            .Select(purchase => new PurchaseReportLineDto
            {
                PurchaseId = purchase.Id,
                InvoiceNumber = purchase.InvoiceNumber,
                SupplierName = purchase.Supplier.Name,
                PurchaseDate = purchase.PurchaseDate,
                SubTotal = purchase.SubTotal,
                Discount = purchase.Discount,
                TotalAmount = purchase.TotalAmount,
                PaymentStatus = purchase.PaymentStatus
            });

        var paged = await orderedQuery.ToPagedResultAsync(query, cancellationToken);

        return new PurchaseReportResultDto
        {
            TotalAmount = totals?.TotalAmount ?? 0m,
            TotalDiscount = totals?.TotalDiscount ?? 0m,
            TotalTransactions = totals?.TotalTransactions ?? 0,
            Purchases = paged
        };
    }

    public async Task<ProfitReportResultDto> GetProfitReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var saleItemsQuery = ReportQueryHelper.ApplySaleItemFilters(
            _context.SaleItems.AsNoTracking(),
            query);

        var salesByDay = saleItemsQuery
            .GroupBy(item => DateOnly.FromDateTime(item.Sale.SaleDate))
            .Select(group => new
            {
                PeriodDate = group.Key,
                Revenue = group.Sum(item => item.LineTotal),
                CostOfGoodsSold = group.Sum(item => item.Quantity * item.MedicineBatch.PurchasePrice)
            });

        var returnItemsQuery = ReportQueryHelper.ApplySalesReturnItemFilters(
            _context.SalesReturnItems.AsNoTracking(),
            query);

        var returnsByDay = returnItemsQuery
            .GroupBy(item => DateOnly.FromDateTime(item.SalesReturn.ReturnDate))
            .Select(group => new
            {
                PeriodDate = group.Key,
                ReturnImpact = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            });

        var salesList = await salesByDay.ToListAsync(cancellationToken);
        var returnsList = await returnsByDay.ToListAsync(cancellationToken);
        var returnsLookup = returnsList.ToDictionary(entry => entry.PeriodDate, entry => entry.ReturnImpact);

        var allLines = salesList
            .Select(entry =>
            {
                var returnImpact = returnsLookup.GetValueOrDefault(entry.PeriodDate, 0m);
                var grossProfit = entry.Revenue - entry.CostOfGoodsSold;
                return new ProfitReportLineDto
                {
                    PeriodDate = entry.PeriodDate,
                    Revenue = entry.Revenue,
                    CostOfGoodsSold = entry.CostOfGoodsSold,
                    GrossProfit = grossProfit,
                    SalesReturnImpact = returnImpact,
                    NetProfit = grossProfit - returnImpact
                };
            })
            .Concat(returnsList
                .Where(entry => !salesList.Any(sale => sale.PeriodDate == entry.PeriodDate))
                .Select(entry => new ProfitReportLineDto
                {
                    PeriodDate = entry.PeriodDate,
                    Revenue = 0m,
                    CostOfGoodsSold = 0m,
                    GrossProfit = 0m,
                    SalesReturnImpact = entry.ReturnImpact,
                    NetProfit = -entry.ReturnImpact
                }))
            .OrderByDescending(line => line.PeriodDate)
            .ToList();

        var totalRevenue = allLines.Sum(line => line.Revenue);
        var totalCogs = allLines.Sum(line => line.CostOfGoodsSold);
        var totalGrossProfit = allLines.Sum(line => line.GrossProfit);
        var totalReturnImpact = allLines.Sum(line => line.SalesReturnImpact);
        var totalNetProfit = allLines.Sum(line => line.NetProfit);

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;
        var totalCount = allLines.Count;
        var pagedItems = allLines
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new ProfitReportResultDto
        {
            TotalRevenue = totalRevenue,
            TotalCostOfGoodsSold = totalCogs,
            TotalGrossProfit = totalGrossProfit,
            TotalSalesReturnImpact = totalReturnImpact,
            TotalNetProfit = totalNetProfit,
            ProfitMarginPercent = totalRevenue > 0
                ? Math.Round(totalNetProfit / totalRevenue * 100m, 2)
                : 0m,
            Lines = new PagedResult<ProfitReportLineDto>
            {
                Items = pagedItems,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<InventoryReportResultDto> GetInventoryReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var medicinesQuery = ReportQueryHelper.ApplyMedicineFilters(
            _context.Medicines.AsNoTracking().Include(medicine => medicine.Category),
            query);

        var projectedQuery = medicinesQuery
            .Select(medicine => new InventoryReportLineDto
            {
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                Barcode = medicine.Barcode,
                CategoryName = medicine.Category.Name,
                TotalRemainingQuantity = medicine.Batches
                    .Where(batch => batch.IsActive)
                    .Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch =>
                        batch.IsActive &&
                        batch.ExpiryDate >= today &&
                        batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                ReorderLevel = medicine.ReorderLevel,
                CostValue = medicine.Batches
                    .Where(batch => batch.IsActive)
                    .Sum(batch => batch.RemainingQuantity * batch.PurchasePrice),
                RetailValue = medicine.Batches
                    .Where(batch => batch.IsActive)
                    .Sum(batch => batch.RemainingQuantity * batch.SalePrice),
                BatchCount = medicine.Batches.Count(batch => batch.IsActive)
            })
            .Select(line => new InventoryReportLineDto
            {
                MedicineId = line.MedicineId,
                MedicineName = line.MedicineName,
                Barcode = line.Barcode,
                CategoryName = line.CategoryName,
                TotalRemainingQuantity = line.TotalRemainingQuantity,
                SellableQuantity = line.SellableQuantity,
                ReorderLevel = line.ReorderLevel,
                IsLowStock = line.SellableQuantity <= line.ReorderLevel,
                CostValue = line.CostValue,
                RetailValue = line.RetailValue,
                BatchCount = line.BatchCount
            })
            .OrderBy(line => line.MedicineName);

        var totals = await projectedQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                TotalCostValue = group.Sum(line => line.CostValue),
                TotalRetailValue = group.Sum(line => line.RetailValue),
                TotalMedicines = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var paged = await projectedQuery.ToPagedResultAsync(query, cancellationToken);

        return new InventoryReportResultDto
        {
            TotalCostValue = totals?.TotalCostValue ?? 0m,
            TotalRetailValue = totals?.TotalRetailValue ?? 0m,
            TotalMedicines = totals?.TotalMedicines ?? 0,
            Items = paged
        };
    }

    public async Task<LowStockReportResultDto> GetLowStockReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var medicinesQuery = ReportQueryHelper.ApplyMedicineFilters(
            _context.Medicines.AsNoTracking(),
            query);

        var lowStockQuery = medicinesQuery
            .Select(medicine => new StockSummaryDto
            {
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                Barcode = medicine.Barcode,
                TotalRemainingQuantity = medicine.Batches
                    .Where(batch => batch.IsActive)
                    .Sum(batch => batch.RemainingQuantity),
                SellableQuantity = medicine.Batches
                    .Where(batch =>
                        batch.IsActive &&
                        batch.ExpiryDate >= today &&
                        batch.RemainingQuantity > 0)
                    .Sum(batch => batch.RemainingQuantity),
                ReorderLevel = medicine.ReorderLevel,
                BatchCount = medicine.Batches.Count(batch => batch.IsActive)
            })
            .Select(summary => new StockSummaryDto
            {
                MedicineId = summary.MedicineId,
                MedicineName = summary.MedicineName,
                Barcode = summary.Barcode,
                TotalRemainingQuantity = summary.TotalRemainingQuantity,
                SellableQuantity = summary.SellableQuantity,
                ReorderLevel = summary.ReorderLevel,
                IsLowStock = summary.SellableQuantity <= summary.ReorderLevel,
                BatchCount = summary.BatchCount
            })
            .Where(summary => summary.IsLowStock)
            .OrderBy(summary => summary.TotalRemainingQuantity);

        var totalCount = await lowStockQuery.CountAsync(cancellationToken);
        var paged = await lowStockQuery.ToPagedResultAsync(query, cancellationToken);

        return new LowStockReportResultDto
        {
            TotalLowStockMedicines = totalCount,
            Medicines = paged
        };
    }

    public async Task<ExpiryReportResultDto> GetExpiryReportAsync(
        ExpiryReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var threshold = today.AddDays(query.WithinDays);

        var batchesQuery = _context.MedicineBatches
            .AsNoTracking()
            .Where(batch => batch.RemainingQuantity > 0);

        if (query.MedicineId.HasValue)
        {
            batchesQuery = batchesQuery.Where(batch => batch.MedicineId == query.MedicineId.Value);
        }

        if (query.CategoryId.HasValue)
        {
            batchesQuery = batchesQuery.Where(batch => batch.Medicine.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            batchesQuery = batchesQuery.Where(batch =>
                batch.Medicine.Name.Contains(search) ||
                batch.BatchNumber.Contains(search));
        }

        var expiredQuery = batchesQuery.Where(batch => batch.ExpiryDate < today);
        var expiringQuery = batchesQuery.Where(batch =>
            batch.IsActive &&
            batch.ExpiryDate >= today &&
            batch.ExpiryDate <= threshold);

        var totalExpired = query.IncludeExpired
            ? await expiredQuery.CountAsync(cancellationToken)
            : 0;

        var totalExpiring = query.IncludeExpiring
            ? await expiringQuery.CountAsync(cancellationToken)
            : 0;

        IQueryable<Domain.Entities.MedicineBatch> resultQuery;

        if (query.IncludeExpired && query.IncludeExpiring)
        {
            resultQuery = batchesQuery.Where(batch =>
                batch.ExpiryDate < today ||
                (batch.IsActive && batch.ExpiryDate >= today && batch.ExpiryDate <= threshold));
        }
        else if (query.IncludeExpired)
        {
            resultQuery = expiredQuery;
        }
        else if (query.IncludeExpiring)
        {
            resultQuery = expiringQuery;
        }
        else
        {
            resultQuery = batchesQuery.Where(_ => false);
        }

        var projectedQuery = resultQuery
            .OrderBy(batch => batch.ExpiryDate)
            .Select(batch => new BatchStockDto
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
            });

        var paged = await projectedQuery.ToPagedResultAsync(query, cancellationToken);

        return new ExpiryReportResultDto
        {
            TotalExpiredBatches = totalExpired,
            TotalExpiringBatches = totalExpiring,
            Batches = paged
        };
    }

    public async Task<MedicineSalesReportResultDto> GetMedicineSalesReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var saleItemsQuery = ReportQueryHelper.ApplySaleItemFilters(
            _context.SaleItems.AsNoTracking(),
            query);

        var groupedQuery = saleItemsQuery
            .GroupBy(item => new
            {
                item.MedicineId,
                item.Medicine.Name,
                item.Medicine.Barcode,
                CategoryName = item.Medicine.Category.Name
            })
            .Select(group => new MedicineSalesReportLineDto
            {
                MedicineId = group.Key.MedicineId,
                MedicineName = group.Key.Name,
                Barcode = group.Key.Barcode,
                CategoryName = group.Key.CategoryName,
                TotalQuantitySold = group.Sum(item => item.Quantity),
                TotalRevenue = group.Sum(item => item.LineTotal),
                TotalCost = group.Sum(item => item.Quantity * item.MedicineBatch.PurchasePrice),
                GrossProfit = group.Sum(item => item.LineTotal - (item.Quantity * item.MedicineBatch.PurchasePrice))
            })
            .OrderByDescending(line => line.TotalRevenue);

        var totals = await groupedQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                TotalRevenue = group.Sum(line => line.TotalRevenue),
                TotalCost = group.Sum(line => line.TotalCost),
                TotalGrossProfit = group.Sum(line => line.GrossProfit),
                TotalMedicines = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var paged = await groupedQuery.ToPagedResultAsync(query, cancellationToken);

        return new MedicineSalesReportResultDto
        {
            TotalRevenue = totals?.TotalRevenue ?? 0m,
            TotalCost = totals?.TotalCost ?? 0m,
            TotalGrossProfit = totals?.TotalGrossProfit ?? 0m,
            TotalMedicines = totals?.TotalMedicines ?? 0,
            Medicines = paged
        };
    }

    public async Task<PeriodSalesReportResultDto> GetPeriodSalesReportAsync(
        PeriodSalesReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var salesQuery = ReportQueryHelper.ApplySaleFilters(
            _context.Sales.AsNoTracking(),
            query);

        var grandTotals = await salesQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                GrandTotalRevenue = group.Sum(sale => sale.TotalAmount),
                GrandTotalTransactions = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        IQueryable<PeriodSalesReportLineDto> groupedQuery = query.GroupBy switch
        {
            SalesPeriodGroupBy.Monthly => salesQuery
                .GroupBy(sale => new { sale.SaleDate.Year, sale.SaleDate.Month })
                .Select(group => new PeriodSalesReportLineDto
                {
                    Year = group.Key.Year,
                    Month = group.Key.Month,
                    Day = null,
                    PeriodLabel = group.Key.Year + "-" + group.Key.Month,
                    TransactionCount = group.Count(),
                    TotalRevenue = group.Sum(sale => sale.TotalAmount),
                    TotalDiscount = group.Sum(sale => sale.Discount),
                    TotalTax = group.Sum(sale => sale.Tax)
                }),
            SalesPeriodGroupBy.Yearly => salesQuery
                .GroupBy(sale => sale.SaleDate.Year)
                .Select(group => new PeriodSalesReportLineDto
                {
                    Year = group.Key,
                    Month = null,
                    Day = null,
                    PeriodLabel = group.Key.ToString(),
                    TransactionCount = group.Count(),
                    TotalRevenue = group.Sum(sale => sale.TotalAmount),
                    TotalDiscount = group.Sum(sale => sale.Discount),
                    TotalTax = group.Sum(sale => sale.Tax)
                }),
            _ => salesQuery
                .GroupBy(sale => DateOnly.FromDateTime(sale.SaleDate))
                .Select(group => new PeriodSalesReportLineDto
                {
                    Year = group.Key.Year,
                    Month = group.Key.Month,
                    Day = group.Key.Day,
                    PeriodLabel = group.Key.ToString("yyyy-MM-dd"),
                    TransactionCount = group.Count(),
                    TotalRevenue = group.Sum(sale => sale.TotalAmount),
                    TotalDiscount = group.Sum(sale => sale.Discount),
                    TotalTax = group.Sum(sale => sale.Tax)
                })
        };

        groupedQuery = groupedQuery.OrderByDescending(line => line.Year)
            .ThenByDescending(line => line.Month)
            .ThenByDescending(line => line.Day);

        var paged = await groupedQuery.ToPagedResultAsync(query, cancellationToken);

        return new PeriodSalesReportResultDto
        {
            GroupBy = query.GroupBy,
            GrandTotalRevenue = grandTotals?.GrandTotalRevenue ?? 0m,
            GrandTotalTransactions = grandTotals?.GrandTotalTransactions ?? 0,
            Periods = paged
        };
    }

    public async Task<OutstandingReportResultDto> GetCustomerOutstandingReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var allQuery = new PaginationQuery
        {
            Page = 1,
            PageSize = int.MaxValue,
            Search = query.Search
        };
        var allOutstanding = await _customerLedgerService.GetOutstandingAsync(allQuery, cancellationToken);
        var outstanding = await _customerLedgerService.GetOutstandingAsync(query, cancellationToken);
        return new OutstandingReportResultDto
        {
            TotalOutstanding = allOutstanding.Items.Sum(item => item.CurrentBalance),
            Items = new PagedResult<OutstandingReportLineDto>
            {
                Items = outstanding.Items.Select(item => new OutstandingReportLineDto
                {
                    PartyId = item.PartyId,
                    PartyName = item.PartyName,
                    Phone = item.Phone,
                    OpeningBalance = item.OpeningBalance,
                    CurrentBalance = item.CurrentBalance,
                    LastTransactionDate = item.LastTransactionDate
                }).ToList(),
                Page = outstanding.Page,
                PageSize = outstanding.PageSize,
                TotalCount = outstanding.TotalCount
            }
        };
    }

    public async Task<OutstandingReportResultDto> GetSupplierOutstandingReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var allQuery = new PaginationQuery
        {
            Page = 1,
            PageSize = int.MaxValue,
            Search = query.Search
        };
        var allOutstanding = await _supplierLedgerService.GetOutstandingAsync(allQuery, cancellationToken);
        var outstanding = await _supplierLedgerService.GetOutstandingAsync(query, cancellationToken);
        return new OutstandingReportResultDto
        {
            TotalOutstanding = allOutstanding.Items.Sum(item => item.CurrentBalance),
            Items = new PagedResult<OutstandingReportLineDto>
            {
                Items = outstanding.Items.Select(item => new OutstandingReportLineDto
                {
                    PartyId = item.PartyId,
                    PartyName = item.PartyName,
                    Phone = item.Phone,
                    OpeningBalance = item.OpeningBalance,
                    CurrentBalance = item.CurrentBalance,
                    LastTransactionDate = item.LastTransactionDate
                }).ToList(),
                Page = outstanding.Page,
                PageSize = outstanding.PageSize,
                TotalCount = outstanding.TotalCount
            }
        };
    }

    public async Task<AccountPaymentReportResultDto> GetCustomerPaymentReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var paymentsQuery = _context.CustomerAccountPayments
            .AsNoTracking()
            .Include(payment => payment.Customer)
            .AsQueryable();

        if (query.FromDate.HasValue)
        {
            var fromUtc = query.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(payment => payment.PaymentDate >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var toExclusiveUtc = query.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(payment => payment.PaymentDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            paymentsQuery = paymentsQuery.Where(payment =>
                payment.PaymentNumber.Contains(search) ||
                payment.Customer.Name.Contains(search));
        }

        var totals = await paymentsQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Sum(payment => payment.Amount),
                Count = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var ordered = paymentsQuery
            .OrderByDescending(payment => payment.PaymentDate)
            .Select(payment => new AccountPaymentReportLineDto
            {
                PaymentId = payment.Id,
                PartyId = payment.CustomerId,
                PartyName = payment.Customer.Name,
                PaymentNumber = payment.PaymentNumber,
                Amount = payment.Amount,
                PaymentMethod = payment.PaymentMethod.ToString(),
                PaymentDate = payment.PaymentDate,
                Notes = payment.Notes
            });

        var paged = await ordered.ToPagedResultAsync(query, cancellationToken);

        return new AccountPaymentReportResultDto
        {
            TotalAmount = totals?.Total ?? 0m,
            TotalTransactions = totals?.Count ?? 0,
            Payments = paged
        };
    }

    public async Task<AccountPaymentReportResultDto> GetSupplierPaymentReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var paymentsQuery = _context.SupplierAccountPayments
            .AsNoTracking()
            .Include(payment => payment.Supplier)
            .AsQueryable();

        if (query.FromDate.HasValue)
        {
            var fromUtc = query.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(payment => payment.PaymentDate >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var toExclusiveUtc = query.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            paymentsQuery = paymentsQuery.Where(payment => payment.PaymentDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            paymentsQuery = paymentsQuery.Where(payment =>
                payment.PaymentNumber.Contains(search) ||
                payment.Supplier.Name.Contains(search));
        }

        var totals = await paymentsQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Total = group.Sum(payment => payment.Amount),
                Count = group.Count()
            })
            .FirstOrDefaultAsync(cancellationToken);

        var ordered = paymentsQuery
            .OrderByDescending(payment => payment.PaymentDate)
            .Select(payment => new AccountPaymentReportLineDto
            {
                PaymentId = payment.Id,
                PartyId = payment.SupplierId,
                PartyName = payment.Supplier.Name,
                PaymentNumber = payment.PaymentNumber,
                Amount = payment.Amount,
                PaymentMethod = payment.PaymentMethod.ToString(),
                PaymentDate = payment.PaymentDate,
                Notes = payment.Notes
            });

        var paged = await ordered.ToPagedResultAsync(query, cancellationToken);

        return new AccountPaymentReportResultDto
        {
            TotalAmount = totals?.Total ?? 0m,
            TotalTransactions = totals?.Count ?? 0,
            Payments = paged
        };
    }

    public async Task<LedgerReportResultDto> GetCustomerLedgerReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var entriesQuery = _context.CustomerLedgerEntries
            .AsNoTracking()
            .Include(entry => entry.Customer)
            .AsQueryable();

        entriesQuery = ApplyLedgerDateFilter(entriesQuery, query);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            entriesQuery = entriesQuery.Where(entry =>
                entry.ReferenceNumber.Contains(search) ||
                entry.Customer.Name.Contains(search) ||
                (entry.Notes != null && entry.Notes.Contains(search)));
        }

        var totals = await entriesQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Debits = group.Sum(entry => entry.Debit),
                Credits = group.Sum(entry => entry.Credit)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var ordered = entriesQuery
            .OrderByDescending(entry => entry.EntryDate)
            .Select(entry => new LedgerReportLineDto
            {
                EntryId = entry.Id,
                PartyId = entry.CustomerId,
                PartyName = entry.Customer.Name,
                TransactionType = entry.TransactionType.ToString(),
                ReferenceNumber = entry.ReferenceNumber,
                Debit = entry.Debit,
                Credit = entry.Credit,
                BalanceAfter = entry.BalanceAfter,
                EntryDate = entry.EntryDate,
                Notes = entry.Notes
            });

        var paged = await ordered.ToPagedResultAsync(query, cancellationToken);

        return new LedgerReportResultDto
        {
            TotalDebits = totals?.Debits ?? 0m,
            TotalCredits = totals?.Credits ?? 0m,
            Entries = paged
        };
    }

    public async Task<LedgerReportResultDto> GetSupplierLedgerReportAsync(
        ReportFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        var entriesQuery = _context.SupplierLedgerEntries
            .AsNoTracking()
            .Include(entry => entry.Supplier)
            .AsQueryable();

        entriesQuery = ApplySupplierLedgerDateFilter(entriesQuery, query);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            entriesQuery = entriesQuery.Where(entry =>
                entry.ReferenceNumber.Contains(search) ||
                entry.Supplier.Name.Contains(search) ||
                (entry.Notes != null && entry.Notes.Contains(search)));
        }

        var totals = await entriesQuery
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Debits = group.Sum(entry => entry.Debit),
                Credits = group.Sum(entry => entry.Credit)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var ordered = entriesQuery
            .OrderByDescending(entry => entry.EntryDate)
            .Select(entry => new LedgerReportLineDto
            {
                EntryId = entry.Id,
                PartyId = entry.SupplierId,
                PartyName = entry.Supplier.Name,
                TransactionType = entry.TransactionType.ToString(),
                ReferenceNumber = entry.ReferenceNumber,
                Debit = entry.Debit,
                Credit = entry.Credit,
                BalanceAfter = entry.BalanceAfter,
                EntryDate = entry.EntryDate,
                Notes = entry.Notes
            });

        var paged = await ordered.ToPagedResultAsync(query, cancellationToken);

        return new LedgerReportResultDto
        {
            TotalDebits = totals?.Debits ?? 0m,
            TotalCredits = totals?.Credits ?? 0m,
            Entries = paged
        };
    }

    private static IQueryable<Domain.Entities.CustomerLedgerEntry> ApplyLedgerDateFilter(
        IQueryable<Domain.Entities.CustomerLedgerEntry> query,
        ReportFilterQuery filter)
    {
        if (filter.FromDate.HasValue)
        {
            var fromUtc = filter.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(entry => entry.EntryDate >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusiveUtc = filter.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(entry => entry.EntryDate < toExclusiveUtc);
        }

        return query;
    }

    private static IQueryable<Domain.Entities.SupplierLedgerEntry> ApplySupplierLedgerDateFilter(
        IQueryable<Domain.Entities.SupplierLedgerEntry> query,
        ReportFilterQuery filter)
    {
        if (filter.FromDate.HasValue)
        {
            var fromUtc = filter.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(entry => entry.EntryDate >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toExclusiveUtc = filter.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(entry => entry.EntryDate < toExclusiveUtc);
        }

        return query;
    }
}
