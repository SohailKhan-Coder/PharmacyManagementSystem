namespace PharmacyManagementSystem.Infrastructure.Configuration;

public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    /// <summary>
    /// When true, pending EF Core migrations are applied automatically at startup.
    /// Recommended for development and containerized demos only; use a dedicated
    /// migration job or CI/CD step in production.
    /// </summary>
    public bool ApplyMigrationsOnStartup { get; set; }
}
