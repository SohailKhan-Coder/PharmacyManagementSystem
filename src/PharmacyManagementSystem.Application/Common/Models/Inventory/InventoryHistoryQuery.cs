namespace PharmacyManagementSystem.Application.Common.Models.Inventory;

public sealed class InventoryHistoryQuery : Models.PaginationQuery
{
    public Guid? MedicineId { get; set; }

    public Guid? MedicineBatchId { get; set; }
}
