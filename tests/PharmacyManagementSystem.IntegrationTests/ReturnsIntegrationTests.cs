using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class ReturnsIntegrationTests
{
    private readonly HttpClient _client;

    public ReturnsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task PurchaseReturn_ReducesInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 100);
        var purchaseItemId = purchase.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/purchase-returns", new
        {
            returnNumber = $"PR-{suffix}",
            purchaseId = purchase.Id,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 20, returnReason = 3 } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var stock = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stock!.TotalRemainingQuantity.Should().Be(80);
    }

    [Fact]
    public async Task SalesReturn_RestoresInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 100);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-RET-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 30 } }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        var saleItemId = sale!.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 10, returnReason = 1 } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var stock = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stock!.TotalRemainingQuantity.Should().Be(80);
    }

    [Fact]
    public async Task SalesReturn_ExcessiveQuantity_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 50);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-EXCESS-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 10 } }
        });
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-FAIL-{suffix}",
            saleId = sale!.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId = sale.Items[0].Id, quantity = 999, returnReason = 1 } }
        });

        returnResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
