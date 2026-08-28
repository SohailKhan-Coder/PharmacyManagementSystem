namespace PharmacyManagementSystem.Infrastructure.Configuration;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = [];
}

public sealed class RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public int PermitLimit { get; set; } = 100;

    public int WindowSeconds { get; set; } = 60;

    public int LoginPermitLimit { get; set; } = 10;
}

public sealed class SeedSettings
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }

    public string? SuperAdminEmail { get; set; }

    public string? SuperAdminPassword { get; set; }
}
