namespace PharmacyManagementSystem.Application.Common.Models.SalesReturns;

public sealed class CreateSalesReturnRequest
{
    public string ReturnNumber { get; set; } = string.Empty;

    public Guid SaleId { get; set; }

    public DateTime ReturnDate { get; set; }

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public List<CreateSalesReturnItemRequest> Items { get; set; } = [];
}
