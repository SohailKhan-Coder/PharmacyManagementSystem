namespace PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;

public sealed class PurchaseReturnDto
{
    public Guid Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public Guid PurchaseId { get; set; }

    public string PurchaseInvoiceNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public DateOnly ReturnDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public IReadOnlyList<PurchaseReturnItemDto> Items { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
