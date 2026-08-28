using PharmacyManagementSystem.Domain.Enums;



namespace PharmacyManagementSystem.Application.Common.Models.Sales;



public sealed class CreateSaleRequest

{

    public string InvoiceNumber { get; set; } = string.Empty;



    public Guid CustomerId { get; set; }



    public DateTime SaleDate { get; set; }



    public decimal Discount { get; set; }



    public decimal Tax { get; set; }



    public string? Notes { get; set; }



    public List<CreateSaleLineRequest> Items { get; set; } = [];



    public SalePaymentRequest Payment { get; set; } = null!;



    public string? IdempotencyKey { get; set; }

}

