using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Sales;

public sealed class PaymentDto
{
    public Guid Id { get; set; }

    public Guid SaleId { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public PaymentStatus PaymentStatus { get; set; }

    public decimal Amount { get; set; }

    public decimal AmountReceived { get; set; }

    public decimal ChangeAmount { get; set; }

    public string? TransactionReference { get; set; }

    public DateTime PaymentDate { get; set; }

    public DateTime CreatedAt { get; set; }
}
