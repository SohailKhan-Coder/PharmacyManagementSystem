namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class CreateSaleLineRequest
{
    public Guid MedicineId { get; set; }

    public int Quantity { get; set; }
}
