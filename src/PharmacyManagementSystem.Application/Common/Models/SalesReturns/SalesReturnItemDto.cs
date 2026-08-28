using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.SalesReturns;

public sealed class SalesReturnItemDto
{
    public Guid Id { get; set; }

    public Guid SaleItemId { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public Guid MedicineBatchId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public ReturnReason ReturnReason { get; set; }

    public string Reason { get; set; } = string.Empty;

    public bool RestoredToSellableStock { get; set; }
}
