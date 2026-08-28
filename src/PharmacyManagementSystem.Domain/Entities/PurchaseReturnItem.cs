using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class PurchaseReturnItem : Common.BaseEntity
{

    public Guid PurchaseReturnId { get; set; }



    public PurchaseReturn PurchaseReturn { get; set; } = null!;



    public Guid PurchaseItemId { get; set; }



    public PurchaseItem PurchaseItem { get; set; } = null!;



    public Guid MedicineId { get; set; }



    public Medicine Medicine { get; set; } = null!;



    public Guid MedicineBatchId { get; set; }



    public MedicineBatch MedicineBatch { get; set; } = null!;



    public string BatchNumber { get; set; } = string.Empty;



    public DateOnly ExpiryDate { get; set; }



    public int Quantity { get; set; }



    public decimal PurchasePrice { get; set; }



    public decimal LineTotal { get; set; }



    public ReturnReason ReturnReason { get; set; }

    public string Reason { get; set; } = string.Empty;
}

