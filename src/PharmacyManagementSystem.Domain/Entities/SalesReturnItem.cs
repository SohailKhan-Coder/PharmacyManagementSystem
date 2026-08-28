using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class SalesReturnItem : Common.BaseEntity
{

    public Guid SalesReturnId { get; set; }



    public SalesReturn SalesReturn { get; set; } = null!;



    public Guid SaleItemId { get; set; }



    public SaleItem SaleItem { get; set; } = null!;



    public Guid MedicineId { get; set; }



    public Medicine Medicine { get; set; } = null!;



    public Guid MedicineBatchId { get; set; }



    public MedicineBatch MedicineBatch { get; set; } = null!;



    public string BatchNumber { get; set; } = string.Empty;



    public DateOnly ExpiryDate { get; set; }



    public int Quantity { get; set; }



    public decimal UnitPrice { get; set; }



    public decimal LineTotal { get; set; }



    public ReturnReason ReturnReason { get; set; }

    public string Reason { get; set; } = string.Empty;

    public bool RestoredToSellableStock { get; set; }
}

