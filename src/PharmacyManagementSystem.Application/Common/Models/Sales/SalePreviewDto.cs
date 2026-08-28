namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class SalePreviewDto
{
    public decimal SubTotal { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public decimal TotalAmount { get; set; }

    public IReadOnlyList<SalePreviewLineDto> Lines { get; set; } = [];
}

public sealed class SalePreviewLineDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
