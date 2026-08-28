using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Sales;

public sealed class PosPreviewTotalRequest
{
    public Guid CustomerId { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public List<PosLineViewModel> Lines { get; set; } = [];

    public SalePreviewRequest ToRequest() =>
        new()
        {
            CustomerId = CustomerId,
            Discount = Discount,
            Tax = Tax,
            Items = Lines
                .Where(line => line.MedicineId != Guid.Empty && line.Quantity > 0)
                .Select(line => new CreateSaleLineRequest
                {
                    MedicineId = line.MedicineId,
                    Quantity = line.Quantity
                })
                .ToList()
        };
}

public sealed class PosCompleteSaleRequest
{
    public string InvoiceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public string? Notes { get; set; }

    public List<PosLineViewModel> Lines { get; set; } = [];

    public PaymentMethod PaymentMethod { get; set; }

    public decimal AmountReceived { get; set; }

    public string? TransactionReference { get; set; }

    public string? IdempotencyKey { get; set; }

    public CreateSaleRequest ToRequest() =>
        new()
        {
            InvoiceNumber = InvoiceNumber.Trim(),
            CustomerId = CustomerId,
            SaleDate = DateTime.UtcNow,
            Discount = Discount,
            Tax = Tax,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            Items = Lines
                .Where(line => line.MedicineId != Guid.Empty && line.Quantity > 0)
                .Select(line => new CreateSaleLineRequest
                {
                    MedicineId = line.MedicineId,
                    Quantity = line.Quantity
                })
                .ToList(),
            Payment = new SalePaymentRequest
            {
                PaymentMethod = PaymentMethod,
                AmountReceived = AmountReceived,
                TransactionReference = string.IsNullOrWhiteSpace(TransactionReference)
                    ? null
                    : TransactionReference.Trim()
            },
            IdempotencyKey = string.IsNullOrWhiteSpace(IdempotencyKey) ? null : IdempotencyKey.Trim()
        };
}

public sealed class PosCompleteSaleResponse
{
    public bool Success { get; set; }

    public string? Error { get; set; }

    public Guid SaleId { get; set; }

    public string InvoiceNumber { get; set; } = string.Empty;

    public string RedirectUrl { get; set; } = string.Empty;
}

public sealed class PosPreviewTotalResponse
{
    public bool Success { get; set; }

    public string? Error { get; set; }

    public decimal SubTotal { get; set; }

    public decimal Discount { get; set; }

    public decimal Tax { get; set; }

    public decimal TotalAmount { get; set; }
}
