namespace PharmacyManagementSystem.Domain.Entities;

public class MedicineBatch : Common.AuditableEntity
{
    public Guid MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public int Quantity { get; set; }

    public int RemainingQuantity { get; set; }

    public bool IsExpired(DateOnly? asOf = null) =>
        ExpiryDate < (asOf ?? DateOnly.FromDateTime(DateTime.UtcNow));

    public bool CanBeSold(int quantity, DateOnly? asOf = null) =>
        !IsDeleted && IsActive && !IsExpired(asOf) && RemainingQuantity >= quantity && quantity > 0;
}
