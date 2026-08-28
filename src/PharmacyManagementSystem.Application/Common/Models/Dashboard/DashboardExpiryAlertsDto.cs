using PharmacyManagementSystem.Application.Common.Models.Inventory;

namespace PharmacyManagementSystem.Application.Common.Models.Dashboard;

public sealed class DashboardExpiryAlertsDto
{
    public int ExpiredCount { get; set; }

    public int ExpiringWithin30DaysCount { get; set; }

    public int ExpiringWithin60DaysCount { get; set; }

    public int ExpiringWithin90DaysCount { get; set; }

    public IReadOnlyList<BatchStockDto> Expired { get; set; } = [];

    public IReadOnlyList<BatchStockDto> ExpiringWithin30Days { get; set; } = [];

    public IReadOnlyList<BatchStockDto> ExpiringWithin60Days { get; set; } = [];

    public IReadOnlyList<BatchStockDto> ExpiringWithin90Days { get; set; } = [];
}
