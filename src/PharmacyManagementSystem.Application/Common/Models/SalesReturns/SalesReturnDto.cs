namespace PharmacyManagementSystem.Application.Common.Models.SalesReturns;

public sealed class SalesReturnDto
{
    public Guid Id { get; set; }

    public string ReturnNumber { get; set; } = string.Empty;

    public Guid SaleId { get; set; }

    public string SaleInvoiceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public DateTime ReturnDate { get; set; }

    public decimal TotalRefund { get; set; }

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public Guid? RefundPaymentId { get; set; }

    public IReadOnlyList<SalesReturnItemDto> Items { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
