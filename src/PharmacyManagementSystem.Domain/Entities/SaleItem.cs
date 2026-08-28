namespace PharmacyManagementSystem.Domain.Entities;

public class SaleItem : Common.BaseEntity
{
    public Guid SaleId { get; set; }

    public Sale Sale { get; set; } = null!;

    public Guid MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    public Guid MedicineBatchId { get; set; }

    public MedicineBatch MedicineBatch { get; set; } = null!;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
