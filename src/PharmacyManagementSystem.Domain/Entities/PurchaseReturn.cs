namespace PharmacyManagementSystem.Domain.Entities;



public class PurchaseReturn : Common.BaseEntity

{

    public string ReturnNumber { get; set; } = string.Empty;



    public Guid PurchaseId { get; set; }



    public Purchase Purchase { get; set; } = null!;



    public Guid SupplierId { get; set; }



    public Supplier Supplier { get; set; } = null!;



    public DateOnly ReturnDate { get; set; }



    public decimal TotalAmount { get; set; }



    public string? Reason { get; set; }



    public string? Notes { get; set; }



    public Guid? CreatedByUserId { get; set; }



    public ICollection<PurchaseReturnItem> Items { get; set; } = [];

}

