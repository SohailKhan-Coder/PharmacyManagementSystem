namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardChartPointDto
{
    public string Label { get; set; } = string.Empty;

    public decimal Sales { get; set; }

    public decimal Purchases { get; set; }

    public decimal Profit { get; set; }

    public decimal Revenue { get; set; }

    public decimal Cost { get; set; }
}
