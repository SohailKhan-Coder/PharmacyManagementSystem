namespace PharmacyManagementSystem.Application.Common.Models.Medicines;

public sealed class MedicinePosLookupDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Barcode { get; init; } = string.Empty;

    public string? GenericName { get; init; }

    public string? Strength { get; init; }

    public string? Unit { get; init; }

    public bool IsActive { get; init; }

    public int SellableQuantity { get; init; }

    public int TotalRemainingQuantity { get; init; }

    public decimal? DefaultSalePrice { get; init; }
}
