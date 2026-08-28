namespace PharmacyManagementSystem.Application.Common.Models.Inventory;

public sealed class StockAdjustmentRequest
{
    public Guid MedicineBatchId { get; set; }

    public int QuantityChange { get; set; }

    public string Reason { get; set; } = string.Empty;
}
