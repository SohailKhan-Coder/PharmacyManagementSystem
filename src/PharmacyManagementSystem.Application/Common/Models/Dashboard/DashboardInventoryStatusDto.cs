namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardInventoryStatusDto
{
    public int NormalStock { get; set; }

    public int LowStock { get; set; }

    public int OutOfStock { get; set; }

    public int ExpiredBatches { get; set; }
}
