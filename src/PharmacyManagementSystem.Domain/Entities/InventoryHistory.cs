using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class InventoryHistory : Common.BaseEntity
{
    public Guid MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    public Guid MedicineBatchId { get; set; }

    public MedicineBatch MedicineBatch { get; set; } = null!;

    public InventoryTransactionType TransactionType { get; set; }

    public int QuantityChange { get; set; }

    public int PreviousQuantity { get; set; }

    public int NewQuantity { get; set; }

    public string? Notes { get; set; }

    public Guid? ReferenceId { get; set; }

    public string? ReferenceNumber { get; set; }

    public Guid? CreatedByUserId { get; set; }
}
