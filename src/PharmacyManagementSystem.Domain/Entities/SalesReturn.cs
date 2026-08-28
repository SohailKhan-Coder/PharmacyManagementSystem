namespace PharmacyManagementSystem.Domain.Entities;



public class SalesReturn : Common.BaseEntity

{

    public string ReturnNumber { get; set; } = string.Empty;



    public Guid SaleId { get; set; }



    public Sale Sale { get; set; } = null!;



    public Guid CustomerId { get; set; }



    public Customer Customer { get; set; } = null!;



    public DateTime ReturnDate { get; set; }



    public decimal TotalRefund { get; set; }



    public string? Reason { get; set; }



    public string? Notes { get; set; }



    public Guid? CreatedByUserId { get; set; }

    public Guid? RefundPaymentId { get; set; }

    public Payment? RefundPayment { get; set; }

    public ICollection<SalesReturnItem> Items { get; set; } = [];
}

