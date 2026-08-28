namespace PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;

public sealed class CreatePurchaseReturnRequest
{
    public string ReturnNumber { get; set; } = string.Empty;

    public Guid PurchaseId { get; set; }

    public DateOnly ReturnDate { get; set; }

    public string? Reason { get; set; }

    public string? Notes { get; set; }

    public List<CreatePurchaseReturnItemRequest> Items { get; set; } = [];
}
