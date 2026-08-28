using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class ReportQueryHelper
{
    public static (DateTime? FromUtc, DateTime? ToExclusiveUtc) GetSaleDateRange(DateOnly? fromDate, DateOnly? toDate)
    {
        DateTime? fromUtc = fromDate.HasValue
            ? fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
            : null;

        DateTime? toExclusiveUtc = toDate.HasValue
            ? toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
            : null;

        return (fromUtc, toExclusiveUtc);
    }

    public static IQueryable<Sale> ApplySaleFilters(
        IQueryable<Sale> query,
        ReportFilterQuery filter)
    {
        var (fromUtc, toExclusiveUtc) = GetSaleDateRange(filter.FromDate, filter.ToDate);

        if (fromUtc.HasValue)
        {
            query = query.Where(sale => sale.SaleDate >= fromUtc.Value);
        }

        if (toExclusiveUtc.HasValue)
        {
            query = query.Where(sale => sale.SaleDate < toExclusiveUtc.Value);
        }

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(sale =>
                sale.Items.Any(item => item.MedicineId == filter.MedicineId.Value));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(sale =>
                sale.Items.Any(item => item.Medicine.CategoryId == filter.CategoryId.Value));
        }

        if (filter.PaymentMethod.HasValue)
        {
            query = query.Where(sale => sale.PaymentMethod == filter.PaymentMethod.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(sale => sale.CustomerId == filter.CustomerId.Value);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(sale => sale.CreatedByUserId == filter.UserId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(sale =>
                sale.InvoiceNumber.Contains(search) ||
                sale.Customer.Name.Contains(search));
        }

        return query;
    }

    public static IQueryable<Purchase> ApplyPurchaseFilters(
        IQueryable<Purchase> query,
        ReportFilterQuery filter)
    {
        if (filter.FromDate.HasValue)
        {
            query = query.Where(purchase => purchase.PurchaseDate >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(purchase => purchase.PurchaseDate <= filter.ToDate.Value);
        }

        if (filter.SupplierId.HasValue)
        {
            query = query.Where(purchase => purchase.SupplierId == filter.SupplierId.Value);
        }

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(purchase =>
                purchase.Items.Any(item => item.MedicineId == filter.MedicineId.Value));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(purchase =>
                purchase.Items.Any(item => item.Medicine.CategoryId == filter.CategoryId.Value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(purchase =>
                purchase.InvoiceNumber.Contains(search) ||
                purchase.Supplier.Name.Contains(search));
        }

        return query;
    }

    public static IQueryable<SaleItem> ApplySaleItemFilters(
        IQueryable<SaleItem> query,
        ReportFilterQuery filter)
    {
        var (fromUtc, toExclusiveUtc) = GetSaleDateRange(filter.FromDate, filter.ToDate);

        if (fromUtc.HasValue)
        {
            query = query.Where(item => item.Sale.SaleDate >= fromUtc.Value);
        }

        if (toExclusiveUtc.HasValue)
        {
            query = query.Where(item => item.Sale.SaleDate < toExclusiveUtc.Value);
        }

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(item => item.MedicineId == filter.MedicineId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(item => item.Medicine.CategoryId == filter.CategoryId.Value);
        }

        if (filter.PaymentMethod.HasValue)
        {
            query = query.Where(item => item.Sale.PaymentMethod == filter.PaymentMethod.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(item => item.Sale.CustomerId == filter.CustomerId.Value);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(item => item.Sale.CreatedByUserId == filter.UserId.Value);
        }

        return query;
    }

    public static IQueryable<SalesReturn> ApplySalesReturnFilters(
        IQueryable<SalesReturn> query,
        ReportFilterQuery filter)
    {
        var (fromUtc, toExclusiveUtc) = GetSaleDateRange(filter.FromDate, filter.ToDate);

        if (fromUtc.HasValue)
        {
            query = query.Where(entry => entry.ReturnDate >= fromUtc.Value);
        }

        if (toExclusiveUtc.HasValue)
        {
            query = query.Where(entry => entry.ReturnDate < toExclusiveUtc.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(entry => entry.CustomerId == filter.CustomerId.Value);
        }

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(entry =>
                entry.Items.Any(item => item.MedicineId == filter.MedicineId.Value));
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(entry => entry.CreatedByUserId == filter.UserId.Value);
        }

        return query;
    }

    public static IQueryable<SalesReturnItem> ApplySalesReturnItemFilters(
        IQueryable<SalesReturnItem> query,
        ReportFilterQuery filter)
    {
        var (fromUtc, toExclusiveUtc) = GetSaleDateRange(filter.FromDate, filter.ToDate);

        if (fromUtc.HasValue)
        {
            query = query.Where(item => item.SalesReturn.ReturnDate >= fromUtc.Value);
        }

        if (toExclusiveUtc.HasValue)
        {
            query = query.Where(item => item.SalesReturn.ReturnDate < toExclusiveUtc.Value);
        }

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(item => item.MedicineId == filter.MedicineId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(item => item.Medicine.CategoryId == filter.CategoryId.Value);
        }

        if (filter.CustomerId.HasValue)
        {
            query = query.Where(item => item.SalesReturn.CustomerId == filter.CustomerId.Value);
        }

        if (filter.UserId.HasValue)
        {
            query = query.Where(item => item.SalesReturn.CreatedByUserId == filter.UserId.Value);
        }

        return query;
    }

    public static IQueryable<PurchaseReturn> ApplyPurchaseReturnFilters(
        IQueryable<PurchaseReturn> query,
        ReportFilterQuery filter)
    {
        if (filter.FromDate.HasValue)
        {
            query = query.Where(entry => entry.ReturnDate >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(entry => entry.ReturnDate <= filter.ToDate.Value);
        }

        if (filter.SupplierId.HasValue)
        {
            query = query.Where(entry => entry.SupplierId == filter.SupplierId.Value);
        }

        return query;
    }

    public static IQueryable<Medicine> ApplyMedicineFilters(
        IQueryable<Medicine> query,
        ReportFilterQuery filter)
    {
        query = query.Where(medicine => medicine.IsActive);

        if (filter.MedicineId.HasValue)
        {
            query = query.Where(medicine => medicine.Id == filter.MedicineId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(medicine => medicine.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(medicine =>
                medicine.Name.Contains(search) ||
                medicine.Barcode.Contains(search));
        }

        return query;
    }
}
