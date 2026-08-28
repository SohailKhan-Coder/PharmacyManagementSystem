using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using PharmacyManagementSystem.Mvc.Controllers;

namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

public sealed class UnavailableApiMvcWebApplicationFactory : WebApplicationFactory<AccountController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://127.0.0.1:59999"
            });
        });
    }
}
