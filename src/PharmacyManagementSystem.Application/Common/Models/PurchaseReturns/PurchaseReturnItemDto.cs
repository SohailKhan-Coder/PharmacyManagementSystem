using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;

public sealed class PurchaseReturnItemDto
{
    public Guid Id { get; set; }

    public Guid PurchaseItemId { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public Guid MedicineBatchId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal LineTotal { get; set; }

    public ReturnReason ReturnReason { get; set; }

    public string Reason { get; set; } = string.Empty;
}
