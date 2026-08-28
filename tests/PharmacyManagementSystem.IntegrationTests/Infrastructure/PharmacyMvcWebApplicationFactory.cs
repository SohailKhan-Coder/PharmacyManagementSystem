using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PharmacyManagementSystem.Mvc.Controllers;

namespace PharmacyManagementSystem.IntegrationTests.Infrastructure;

public sealed class PharmacyMvcWebApplicationFactory : WebApplicationFactory<AccountController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}
