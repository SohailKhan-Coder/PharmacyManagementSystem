using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Identity;

namespace PharmacyManagementSystem.UnitTests.Configuration;

public sealed class DeployedEnvironmentConfigurationValidatorTests
{
    [Fact]
    public void ValidateApi_Production_MissingSecrets_Throws()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        var environment = new TestHostEnvironment("Production");

        var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(configuration, environment);

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().ContainAll(
                "Connection string is missing",
                "JWT secret is missing",
                "CORS AllowedOrigins is empty");
    }

    [Fact]
    public void ValidateApi_Production_LocalDbAndDevJwt_Throws()
    {
        var previousJwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
        Environment.SetEnvironmentVariable("JWT_SECRET", "PharmacyManagementSystem-LocalDev-JwtSecret-32+");

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Server=(localdb)\\mssqllocaldb;Database=PharmacyManagementDb;Trusted_Connection=True;",
                    ["Cors:AllowedOrigins:0"] = "https://app.example.com",
                    ["Seed:Enabled"] = "false"
                })
                .Build();
            var environment = new TestHostEnvironment("Production");

            var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(configuration, environment);

            act.Should().Throw<InvalidOperationException>()
                .Which.Message.Should().ContainAll("must not use LocalDB", "development default value");
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", previousJwtSecret);
        }
    }

    [Fact]
    public void ValidateApi_Production_SeedEnabled_Throws()
    {
        var configuration = BuildValidProductionApiConfiguration(seedEnabled: true);
        var environment = new TestHostEnvironment("Production");

        var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(configuration, environment);

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Seed:Enabled must be false");
    }

    [Fact]
    public void ValidateApi_Production_DevSeedCredentials_Throws()
    {
        var previousJwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
        Environment.SetEnvironmentVariable("JWT_SECRET", "ProductionSecretKeyWithAtLeastThirtyTwoChars!");

        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] =
                        "Server=prod-sql.example;Database=PharmacyManagementDb;User Id=app;Password=secret;Encrypt=True;",
                    ["Cors:AllowedOrigins:0"] = "https://app.example.com",
                    ["Seed:Enabled"] = "false",
                    ["Seed:SuperAdminEmail"] = IdentitySeedData.DevSuperAdminEmail
                })
                .Build();

            var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(
                configuration,
                new TestHostEnvironment("Production"));

            act.Should().Throw<InvalidOperationException>()
                .Which.Message.Should().Contain("development defaults");
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", previousJwtSecret);
        }
    }

    [Fact]
    public void ValidateApi_Production_ValidConfiguration_DoesNotThrow()
    {
        var previousJwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET");
        Environment.SetEnvironmentVariable("JWT_SECRET", "ProductionSecretKeyWithAtLeastThirtyTwoChars!");

        try
        {
            var configuration = BuildValidProductionApiConfiguration();
            var environment = new TestHostEnvironment("Production");

            var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(configuration, environment);

            act.Should().NotThrow();
        }
        finally
        {
            Environment.SetEnvironmentVariable("JWT_SECRET", previousJwtSecret);
        }
    }

    [Fact]
    public void ValidateApi_Development_SkipsValidation()
    {
        var configuration = new ConfigurationBuilder().Build();
        var environment = new TestHostEnvironment("Development");

        var act = () => DeployedEnvironmentConfigurationValidator.ValidateApi(configuration, environment);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateMvc_Production_HttpApiUrl_Throws()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "http://api.example.com"
            })
            .Build();

        var act = () => PharmacyManagementSystem.Mvc.Configuration.MvcConfigurationValidator.Validate(
            configuration,
            new TestHostEnvironment("Production"));

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("must use HTTPS");
    }

    [Fact]
    public void ValidateMvc_Production_ValidConfiguration_DoesNotThrow()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Api:BaseUrl"] = "https://api.example.com"
            })
            .Build();

        var act = () => PharmacyManagementSystem.Mvc.Configuration.MvcConfigurationValidator.Validate(
            configuration,
            new TestHostEnvironment("Staging"));

        act.Should().NotThrow();
    }

    private static IConfiguration BuildValidProductionApiConfiguration(bool seedEnabled = false)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=prod-sql.example;Database=PharmacyManagementDb;User Id=app;Password=secret;Encrypt=True;",
                ["Cors:AllowedOrigins:0"] = "https://app.example.com",
                ["Seed:Enabled"] = seedEnabled.ToString()
            })
            .Build();
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public TestHostEnvironment(string environmentName) => EnvironmentName = environmentName;

        public string EnvironmentName { get; set; }

        public string ApplicationName { get; set; } = "Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
