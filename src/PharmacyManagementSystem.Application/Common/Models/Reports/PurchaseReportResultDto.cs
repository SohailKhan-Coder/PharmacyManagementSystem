using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Reports;

public sealed class PurchaseReportLineDto
{
    public Guid PurchaseId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public DateOnly PurchaseDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal Discount { get; set; }

    public decimal TotalAmount { get; set; }

    public PaymentStatus PaymentStatus { get; set; }
}

public sealed class PurchaseReportResultDto
{
    public decimal TotalAmount { get; set; }

    public decimal TotalDiscount { get; set; }

    public int TotalTransactions { get; set; }

    public PagedResult<PurchaseReportLineDto> Purchases { get; set; } = new();
}
