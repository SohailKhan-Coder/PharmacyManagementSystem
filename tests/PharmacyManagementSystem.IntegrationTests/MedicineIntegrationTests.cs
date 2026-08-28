using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class MedicineIntegrationTests
{
    private readonly HttpClient _client;

    public MedicineIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CreateMedicine_WithValidData_ReturnsCreated()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);

        var response = await _client.PostAsJsonAsync("/api/medicines", new
        {
            name = $"Medicine {suffix}",
            barcode = $"BAR-{suffix}",
            categoryId,
            companyId,
            reorderLevel = 10,
            isActive = true
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CreateMedicine_WithDuplicateBarcode_ReturnsConflict()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryId = await TestDataFactory.CreateCategoryAsync(_client, suffix);
        var companyId = await TestDataFactory.CreateCompanyAsync(_client, suffix);
        var barcode = $"DUP-{suffix}";

        var first = await _client.PostAsJsonAsync("/api/medicines", new
        {
            name = $"Medicine A {suffix}",
            barcode,
            categoryId,
            companyId,
            reorderLevel = 10,
            isActive = true
        });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var duplicate = await _client.PostAsJsonAsync("/api/medicines", new
        {
            name = $"Medicine B {suffix}",
            barcode,
            categoryId,
            companyId,
            reorderLevel = 10,
            isActive = true
        });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
