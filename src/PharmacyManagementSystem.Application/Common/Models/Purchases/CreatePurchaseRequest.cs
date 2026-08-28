using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Purchases;

public sealed class CreatePurchaseRequest
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public DateOnly PurchaseDate { get; set; }

    public decimal Discount { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    public string? Notes { get; set; }

    public List<CreatePurchaseItemRequest> Items { get; set; } = [];
}
