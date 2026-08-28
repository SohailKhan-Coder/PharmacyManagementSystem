using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Infrastructure.Configuration;

namespace PharmacyManagementSystem.Infrastructure.Identity;

public static class IdentitySeedData
{
    /// <summary>Development-only default credentials. Never use in staging or production.</summary>
    public const string DevSuperAdminEmail = "superadmin@pharmacy.local";

    public const string DevSuperAdminPassword = "SuperAdmin@123";

    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        if (environment.IsProduction() || environment.IsStaging())
        {
            return;
        }

        var seedSettings = configuration.GetSection(SeedSettings.SectionName).Get<SeedSettings>() ?? new SeedSettings();
        var seedEnabled = environment.IsDevelopment() || environment.IsEnvironment("Testing") || seedSettings.Enabled;

        if (!seedEnabled)
        {
            return;
        }

        using var scope = serviceProvider.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeedData");
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>
                {
                    Id = Guid.NewGuid(),
                    Name = role,
                    NormalizedName = role.ToUpperInvariant()
                });
            }
        }

        var superAdminEmail = seedSettings.SuperAdminEmail ?? DevSuperAdminEmail;
        var superAdminPassword = seedSettings.SuperAdminPassword ?? DevSuperAdminPassword;

        if (environment.IsDevelopment())
        {
            logger.LogWarning(
                "Using development SuperAdmin seed ({Email}). This account is disabled outside Development. " +
                "Create a new administrator before staging/production deployment.",
                superAdminEmail);
        }

        var superAdmin = await userManager.FindByEmailAsync(superAdminEmail);
        if (superAdmin is null)
        {
            superAdmin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = superAdminEmail,
                Email = superAdminEmail,
                FirstName = "Super",
                LastName = "Admin",
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(superAdmin, superAdminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(error => error.Description));
                logger.LogError("Failed to seed SuperAdmin user: {Errors}", errors);
                return;
            }

            await userManager.AddToRoleAsync(superAdmin, Roles.SuperAdmin);
            logger.LogInformation("Seeded default SuperAdmin user with email {Email}", superAdminEmail);
        }
    }
}
