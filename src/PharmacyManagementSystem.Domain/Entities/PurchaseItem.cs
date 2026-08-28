namespace PharmacyManagementSystem.Domain.Entities;

public class PurchaseItem : Common.BaseEntity
{
    public Guid PurchaseId { get; set; }

    public Purchase Purchase { get; set; } = null!;

    public Guid MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    public Guid MedicineBatchId { get; set; }

    public MedicineBatch MedicineBatch { get; set; } = null!;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public decimal LineTotal { get; set; }
}
