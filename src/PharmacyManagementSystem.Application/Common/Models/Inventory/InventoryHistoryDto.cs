using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Inventory;

public sealed class InventoryHistoryDto
{
    public Guid Id { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public Guid MedicineBatchId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public InventoryTransactionType TransactionType { get; set; }

    public int QuantityChange { get; set; }

    public int PreviousQuantity { get; set; }

    public int NewQuantity { get; set; }

    public string? Notes { get; set; }

    public Guid? ReferenceId { get; set; }

    public string? ReferenceNumber { get; set; }

    public DateTime CreatedAt { get; set; }
}
