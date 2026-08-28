using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class PurchaseInventoryIntegrationTests
{
    private readonly HttpClient _client;

    public PurchaseInventoryIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CreatePurchase_UpdatesInventoryStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);

        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 75);

        purchase.Id.Should().NotBeEmpty();

        var stockResponse = await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}");
        stockResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var stock = await stockResponse.Content.ReadFromJsonAsync<StockResponse>();
        stock!.TotalRemainingQuantity.Should().Be(75);
    }

    [Fact]
    public async Task StockAdjustment_UpdatesBatchQuantity()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 50);
        var batchId = purchase.Items[0].MedicineBatchId;

        var adjustResponse = await _client.PostAsJsonAsync("/api/inventory/adjustments", new
        {
            medicineBatchId = batchId,
            quantityChange = -5,
            reason = "Damaged units removed"
        });
        adjustResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var stock = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stock!.TotalRemainingQuantity.Should().Be(45);
    }
}
