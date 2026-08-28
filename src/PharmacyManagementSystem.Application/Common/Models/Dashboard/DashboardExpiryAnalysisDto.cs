namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardExpiryAnalysisDto
{
    public int Expired { get; set; }

    public int ExpiringWithin30Days { get; set; }

    public int ExpiringWithin60Days { get; set; }

    public int ExpiringWithin90Days { get; set; }
}
