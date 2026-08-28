namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class TopSellingMedicineDto
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public int TotalQuantitySold { get; set; }

    public decimal TotalRevenue { get; set; }

    public decimal TotalProfit { get; set; }
}
