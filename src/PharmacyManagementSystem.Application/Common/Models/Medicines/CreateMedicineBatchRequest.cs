namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public sealed class CreateMedicineBatchRequest
{
    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public int Quantity { get; set; }

    public int? RemainingQuantity { get; set; }

    public bool IsActive { get; set; } = true;
}
