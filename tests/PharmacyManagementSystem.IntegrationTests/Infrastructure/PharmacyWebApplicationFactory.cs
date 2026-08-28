using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PharmacyManagementSystem.Api.Controllers;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Identity;

namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

public sealed class PharmacyWebApplicationFactory : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    private const string TestJwtSecret = "PharmacyManagementSystemTestSecretKey2026Minimum32Chars!";

    public PharmacyWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", TestJwtSecret);
    }

    public HttpClient AuthenticatedClient { get; private set; } = null!;

    public string BackupStoragePath { get; } =
        Path.Combine(Path.GetTempPath(), "PharmacyTestBackups", Guid.NewGuid().ToString("N"));

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(BackupStoragePath);
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var pending = await db.Database.GetPendingMigrationsAsync();
            if (pending.Any())
            {
                await db.Database.MigrateAsync();
            }

            await IdentitySeedData.SeedAsync(
                Services,
                scope.ServiceProvider.GetRequiredService<IConfiguration>(),
                scope.ServiceProvider.GetRequiredService<IHostEnvironment>());
        }

        AuthenticatedClient = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var token = await LoginAsync(AuthenticatedClient, "superadmin@pharmacy.local", "SuperAdmin@123");
        AuthenticatedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Backup:StoragePath"] = BackupStoragePath,
                ["Backup:AllowAdminRestore"] = "false"
            });
        });
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<BackupSettings>(settings =>
            {
                settings.StoragePath = BackupStoragePath;
                settings.AllowAdminRestore = false;
            });
        });
    }

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.Token;
    }
}

internal sealed class AuthResponse
{
    public string Token { get; set; } = string.Empty;
}
