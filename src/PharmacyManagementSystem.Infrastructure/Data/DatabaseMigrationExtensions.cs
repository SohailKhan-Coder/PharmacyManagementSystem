using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Infrastructure.Configuration;

namespace PharmacyManagementSystem.Infrastructure.Data;

public static class DatabaseMigrationExtensions
{
    /// <summary>
    /// Applies pending EF Core migrations when <see cref="DatabaseSettings.ApplyMigrationsOnStartup"/> is enabled.
    /// </summary>
    public static async Task ApplyPendingMigrationsIfEnabledAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        IHostEnvironment environment,
        CancellationToken cancellationToken = default)
    {
        var databaseSettings = configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>()
            ?? new DatabaseSettings();

        if (!databaseSettings.ApplyMigrationsOnStartup)
        {
            return;
        }

        if (environment.IsProduction())
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigration");
            logger.LogWarning(
                "ApplyMigrationsOnStartup is enabled in Production. Prefer running migrations via CI/CD or a dedicated job.");
        }

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pending = await db.Database.GetPendingMigrationsAsync(cancellationToken);

        if (pending.Any())
        {
            var migrationLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                .CreateLogger("DatabaseMigration");
            migrationLogger.LogInformation(
                "Applying {Count} pending migration(s): {Migrations}",
                pending.Count(),
                string.Join(", ", pending));
            await db.Database.MigrateAsync(cancellationToken);
        }
    }
}
