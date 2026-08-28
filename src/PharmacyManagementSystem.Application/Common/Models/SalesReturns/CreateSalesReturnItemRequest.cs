using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.SalesReturns;

public sealed class CreateSalesReturnItemRequest
{
    public Guid SaleItemId { get; set; }

    public int Quantity { get; set; }

    public ReturnReason ReturnReason { get; set; }

    public string? Notes { get; set; }
}
