namespace PharmacyManagementSystem.Application.Common.Models.Inventory;

public sealed class MedicineStockDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public int TotalRemainingQuantity { get; set; }

    public int SellableQuantity { get; set; }

    public int ExpiredRemainingQuantity { get; set; }

    public int NearExpiryRemainingQuantity { get; set; }

    public int ReorderLevel { get; set; }

    public bool IsLowStock { get; set; }

    public IReadOnlyList<BatchStockDto> Batches { get; set; } = [];
}
