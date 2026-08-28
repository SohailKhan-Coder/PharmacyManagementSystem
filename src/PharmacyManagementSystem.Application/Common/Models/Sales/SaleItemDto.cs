using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class SaleItemDto
{
    public Guid Id { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public Guid MedicineBatchId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
