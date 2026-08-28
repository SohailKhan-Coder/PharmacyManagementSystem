using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class Purchase : Common.BaseEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public DateOnly PurchaseDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal Discount { get; set; }

    public decimal TotalAmount { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    public string? Notes { get; set; }

    public ICollection<PurchaseItem> Items { get; set; } = [];
}
