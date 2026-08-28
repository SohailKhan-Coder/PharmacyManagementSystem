using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Api.Controllers;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

public sealed class UnhealthyDatabaseWebApplicationFactory : WebApplicationFactory<AuthController>
{
    public UnhealthyDatabaseWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", "PharmacyManagementSystemTestSecretKey2026Minimum32Chars!");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                service => service.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    "Server=127.0.0.1,59999;Database=UnavailableDb;User Id=invalid;Password=invalid;TrustServerCertificate=True;Connect Timeout=1"));
        });
    }
}
