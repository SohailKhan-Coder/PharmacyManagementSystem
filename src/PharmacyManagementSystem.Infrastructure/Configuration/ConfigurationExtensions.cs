using Microsoft.Extensions.Configuration;

namespace PharmacyManagementSystem.Infrastructure.Configuration;

public static class ConfigurationExtensions
{
    /// <summary>
    /// Resolves the JWT signing secret from environment variables or configuration.
    /// Environment variable <c>JWT_SECRET</c> takes precedence over <c>Jwt:Secret</c>.
    /// </summary>
    public static string GetJwtSecret(this IConfiguration configuration)
    {
        return Environment.GetEnvironmentVariable("JWT_SECRET")
            ?? configuration[$"{JwtSettings.SectionName}:Secret"]
            ?? string.Empty;
    }

    /// <summary>
    /// Resolves the database connection string from environment variables or configuration.
    /// Environment variable <c>ConnectionStrings__DefaultConnection</c> takes precedence.
    /// </summary>
    public static string? GetDefaultConnectionString(this IConfiguration configuration)
    {
        return configuration.GetConnectionString("DefaultConnection");
    }
}
