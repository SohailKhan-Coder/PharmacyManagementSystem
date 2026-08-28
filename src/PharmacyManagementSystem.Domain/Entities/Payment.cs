using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class Payment : Common.BaseEntity
{
    public Guid SaleId { get; set; }

    public Sale Sale { get; set; } = null!;

    public PaymentMethod PaymentMethod { get; set; }

    public PaymentStatus PaymentStatus { get; set; }

    public decimal Amount { get; set; }

    public decimal AmountReceived { get; set; }

    public decimal ChangeAmount { get; set; }

    public string? TransactionReference { get; set; }

    public DateTime PaymentDate { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public string? IdempotencyKey { get; set; }
}
