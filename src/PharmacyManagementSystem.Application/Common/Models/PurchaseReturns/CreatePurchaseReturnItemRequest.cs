using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;

public sealed class CreatePurchaseReturnItemRequest
{
    public Guid PurchaseItemId { get; set; }

    public int Quantity { get; set; }

    public ReturnReason ReturnReason { get; set; }

    public string? Notes { get; set; }
}
