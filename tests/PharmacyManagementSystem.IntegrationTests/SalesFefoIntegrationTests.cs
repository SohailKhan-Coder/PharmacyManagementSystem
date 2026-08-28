using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class SalesFefoIntegrationTests
{
    private readonly HttpClient _client;

    public SalesFefoIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CreateSale_UsesFefoAcrossMultipleBatches()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        var expirySoon = DateTime.UtcNow.AddMonths(6).ToString("yyyy-MM-dd");
        var expiryLater = DateTime.UtcNow.AddYears(2).ToString("yyyy-MM-dd");

        await _client.PostAsJsonAsync("/api/purchases", new
        {
            invoiceNumber = $"PUR-FEFO-{suffix}",
            supplierId,
            purchaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            discount = 0,
            paymentStatus = 1,
            items = new[]
            {
                new { medicineId, batchNumber = $"EARLY-{suffix}", expiryDate = expirySoon, quantity = 30, purchasePrice = 5m, salePrice = 10m },
                new { medicineId, batchNumber = $"LATE-{suffix}", expiryDate = expiryLater, quantity = 100, purchasePrice = 4m, salePrice = 9m }
            }
        }).ContinueWith(t => t.Result.EnsureSuccessStatusCode());

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-FEFO-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 50 } },
            payment = new { paymentMethod = 0, amountReceived = 10000m }
        });

        saleResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        sale!.Items.Should().HaveCount(2);
        sale.Items.Single(i => i.BatchNumber == $"EARLY-{suffix}").Quantity.Should().Be(30);
        sale.Items.Single(i => i.BatchNumber == $"LATE-{suffix}").Quantity.Should().Be(20);

        var stock = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stock!.TotalRemainingQuantity.Should().Be(80);
    }

    [Fact]
    public async Task CreateSale_WithInsufficientStock_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 5);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-INSUF-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 999 } },
            payment = new { paymentMethod = 0, amountReceived = 99999m }
        });

        saleResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSale_WhenOnlyExpiredStockExists_ReturnsBadRequest()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        var purchase = await TestDataFactory.CreatePurchaseAsync(
            _client, suffix, medicineId, supplierId, quantity: 10);
        var batchId = purchase.Items[0].MedicineBatchId;
        var batches = await (await _client.GetAsync($"/api/medicines/{medicineId}/batches"))
            .Content.ReadFromJsonAsync<List<PharmacyManagementSystem.Application.Common.Models.Medicines.MedicineBatchDto>>();
        var batchNumber = batches!.Single(b => b.Id == batchId).BatchNumber;

        await _client.PutAsJsonAsync(
            $"/api/medicines/{medicineId}/batches/{batchId}",
            new
            {
                batchNumber,
                expiryDate = "2020-01-01",
                purchasePrice = 1m,
                salePrice = 2m,
                quantity = 10,
                remainingQuantity = 10,
                isActive = true
            }).ContinueWith(t => t.Result.EnsureSuccessStatusCode());

        var stock = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stock!.SellableQuantity.Should().Be(0);
        stock.TotalRemainingQuantity.Should().Be(10);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-EXP-ONLY-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 1 } },
            payment = new { paymentMethod = 0, amountReceived = 100m }
        });

        saleResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSale_WhenOnlyExpiredStockExists_UsesValidBatchNotExpired()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        var expiredPurchase = await TestDataFactory.CreatePurchaseAsync(
            _client, $"EXP-{suffix}", medicineId, supplierId, quantity: 10, batchNumber: $"EXPIRED-{suffix}");
        var expiredBatchId = expiredPurchase.Items[0].MedicineBatchId;
        await _client.PutAsJsonAsync(
            $"/api/medicines/{medicineId}/batches/{expiredBatchId}",
            new
            {
                batchNumber = $"EXPIRED-{suffix}",
                expiryDate = "2020-01-01",
                purchasePrice = 1m,
                salePrice = 2m,
                quantity = 10,
                remainingQuantity = 10,
                isActive = true
            }).ContinueWith(t => t.Result.EnsureSuccessStatusCode());

        await TestDataFactory.CreatePurchaseAsync(
            _client,
            $"VALID-{suffix}",
            medicineId,
            supplierId,
            quantity: 10,
            batchNumber: $"VALID-{suffix}");

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"SALE-EXP-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            items = new[] { new { medicineId, quantity = 3 } },
            payment = new { paymentMethod = 0, amountReceived = 100m }
        });

        saleResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleResponse>();
        sale!.Items.Should().ContainSingle();
        sale.Items[0].BatchNumber.Should().Be($"VALID-{suffix}");
    }
}
