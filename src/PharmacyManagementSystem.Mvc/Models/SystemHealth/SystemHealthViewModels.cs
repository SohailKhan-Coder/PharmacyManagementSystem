namespace PharmacyManagementSystem.Mvc.Models.SystemHealth;

public sealed class SystemHealthStatusViewModel
{
    public string ApplicationStatus { get; set; } = "Unknown";

    public string ApiStatus { get; set; } = "Unknown";

    public string DatabaseStatus { get; set; } = "Unknown";

    public DateTime CheckedAtUtc { get; set; }

    public DateTime? LastSuccessfulHealthCheckUtc { get; set; }
}
