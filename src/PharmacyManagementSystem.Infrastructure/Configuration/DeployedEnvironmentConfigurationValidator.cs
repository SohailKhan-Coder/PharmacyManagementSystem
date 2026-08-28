using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using PharmacyManagementSystem.Infrastructure.Identity;

namespace PharmacyManagementSystem.Infrastructure.Configuration;

/// <summary>
/// Validates required configuration for staging and production deployments.
/// Development and Testing environments skip these checks.
/// </summary>
public static class DeployedEnvironmentConfigurationValidator
{
    public static void ValidateApi(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!RequiresValidation(environment))
        {
            return;
        }

        var errors = new List<string>();

        ValidateSharedSecrets(configuration, errors);
        ValidateSeedDisabled(configuration, errors);

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "API configuration validation failed:\n- " + string.Join("\n- ", errors));
        }
    }

    private static bool RequiresValidation(IHostEnvironment environment) =>
        environment.IsProduction() || environment.IsStaging();

    private static void ValidateSharedSecrets(IConfiguration configuration, List<string> errors)
    {
        var connectionString = configuration.GetDefaultConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            errors.Add(
                "Connection string is missing. Set ConnectionStrings__DefaultConnection environment variable.");
        }
        else if (connectionString.Contains("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(
                "Staging/production must not use LocalDB. Configure SQL Server via ConnectionStrings__DefaultConnection.");
        }

        var jwtSecret = configuration.GetJwtSecret();
        if (string.IsNullOrWhiteSpace(jwtSecret))
        {
            errors.Add("JWT secret is missing. Set JWT_SECRET environment variable (minimum 32 characters).");
        }
        else if (jwtSecret.Length < 32)
        {
            errors.Add("JWT_SECRET must be at least 32 characters long.");
        }
        else if (IsKnownDevelopmentJwtSecret(jwtSecret))
        {
            errors.Add("JWT_SECRET must not use the development default value in staging/production.");
        }

        var corsSettings = configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();
        if (corsSettings.AllowedOrigins.Length == 0)
        {
            errors.Add(
                "CORS AllowedOrigins is empty. Set Cors__AllowedOrigins__0 (and additional indexes) for your front-end origin(s).");
        }
    }

    private static void ValidateSeedDisabled(IConfiguration configuration, List<string> errors)
    {
        var seedSettings = configuration.GetSection(SeedSettings.SectionName).Get<SeedSettings>() ?? new SeedSettings();
        if (seedSettings.Enabled)
        {
            errors.Add(
                "Seed:Enabled must be false in staging/production. Create the initial administrator through a controlled deployment process.");
        }

        if (UsesDevelopmentSeedCredentials(seedSettings))
        {
            errors.Add(
                "Seed credentials must not use development defaults (superadmin@pharmacy.local / SuperAdmin@123) in staging/production.");
        }
    }

    internal static bool UsesDevelopmentSeedCredentials(SeedSettings settings) =>
        string.Equals(settings.SuperAdminEmail, IdentitySeedData.DevSuperAdminEmail, StringComparison.OrdinalIgnoreCase)
        || string.Equals(settings.SuperAdminPassword, IdentitySeedData.DevSuperAdminPassword, StringComparison.Ordinal);

    internal static bool IsKnownDevelopmentJwtSecret(string jwtSecret) =>
        string.Equals(jwtSecret, "PharmacyManagementSystem-LocalDev-JwtSecret-32+", StringComparison.Ordinal);
}
