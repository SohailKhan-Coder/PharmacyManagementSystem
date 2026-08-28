using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class DashboardIntegrationTests
{
    private readonly HttpClient _client;
    private readonly PharmacyWebApplicationFactory _factory;

    public DashboardIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task Dashboard_ReturnsSummaryMetrics()
    {
        var response = await _client.GetAsync("/api/dashboard");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var dashboard = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        dashboard.Should().NotBeNull();
        dashboard!.TotalMedicines.Should().BeGreaterThan(0);
        dashboard.InventoryValue.Should().BeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task Dashboard_ReflectsTodaysPurchaseAndSale()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, $"DASH-P-{suffix}", medicineId, supplierId, quantity: 40);

        await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"DASH-S-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 10 } }
        }).ContinueWith(t => t.Result.EnsureSuccessStatusCode());

        var dashboard = await (await _client.GetAsync("/api/dashboard"))
            .Content.ReadFromJsonAsync<DashboardResponse>();

        dashboard!.TodayPurchases.Should().BeGreaterThan(0);
        dashboard.TodaySales.Should().BeGreaterThan(0);
    }
}

[Collection("Integration")]
public sealed class MigrationIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;

    public MigrationIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Database_HasNoPendingMigrations()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pending = db.Database.GetPendingMigrations().ToList();
        pending.Should().BeEmpty("All EF Core migrations should be applied to the test database.");
    }

    [Fact]
    public void Database_ModelContainsCoreEntities()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.Model.FindEntityType(typeof(Domain.Entities.Medicine)).Should().NotBeNull();
        db.Model.FindEntityType(typeof(Domain.Entities.AuditLog)).Should().NotBeNull();
        db.Model.FindEntityType(typeof(Domain.Entities.Sale)).Should().NotBeNull();
    }
}
