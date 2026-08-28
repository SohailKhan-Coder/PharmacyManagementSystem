namespace PharmacyManagementSystem.Application.Common.Models.Inventory;

public sealed class BatchStockDto
{
    public Guid BatchId { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public int RemainingQuantity { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public bool IsExpired { get; set; }

    public bool IsActive { get; set; }

    public int DaysUntilExpiry { get; set; }
}
