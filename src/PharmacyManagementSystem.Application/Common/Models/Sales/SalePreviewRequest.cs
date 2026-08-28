namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class SalePreviewRequest
{
    public Guid CustomerId { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public List<CreateSaleLineRequest> Items { get; set; } = [];
}
