namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public sealed class MedicineBatchDto
{
    public Guid Id { get; set; }

    public Guid MedicineId { get; set; }

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public int Quantity { get; set; }

    public int RemainingQuantity { get; set; }

    public bool IsExpired { get; set; }

    public bool CanBeSold { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
