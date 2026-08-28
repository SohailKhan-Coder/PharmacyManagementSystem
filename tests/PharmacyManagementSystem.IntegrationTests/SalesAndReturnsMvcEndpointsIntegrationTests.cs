using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies sales, invoice, and return API endpoints consumed by the MVC Sales and Returns modules.
/// </summary>
[Collection("Integration")]
public sealed class SalesAndReturnsMvcEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public SalesAndReturnsMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task SalesEndpoints_SupportHistorySearchDetailsAndInvoice()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        var invoice = $"MVC-SALE-{suffix}";

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 50);

        var create = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = invoice,
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 5 } }
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await create.Content.ReadFromJsonAsync<SaleDto>())!;

        var list = await _client.GetAsync($"/api/sales?page=1&pageSize=10&search={suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        var paged = (await list.Content.ReadFromJsonAsync<PagedResult<SaleDto>>())!;
        paged.Items.Should().Contain(s => s.InvoiceNumber == invoice);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dateFilter = await _client.GetAsync(
            $"/api/sales?page=1&pageSize=10&dateFrom={today:yyyy-MM-dd}&dateTo={today:yyyy-MM-dd}&search={suffix}");
        dateFilter.StatusCode.Should().Be(HttpStatusCode.OK);

        var details = await _client.GetAsync($"/api/sales/{created.Id}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);
        (await details.Content.ReadFromJsonAsync<SaleDto>())!.Items.Should().NotBeEmpty();

        var invoiceResponse = await _client.GetAsync($"/api/sales/{created.Id}/invoice");
        invoiceResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await invoiceResponse.Content.ReadFromJsonAsync<SaleDto>())!.InvoiceNumber.Should().Be(invoice);
    }

    [Fact]
    public async Task SalesReturnEndpoints_SupportCreateAndHistory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 100);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"MVC-SR-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 10000m },
            items = new[] { new { medicineId, quantity = 20 } }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = (await saleResponse.Content.ReadFromJsonAsync<SaleDto>())!;
        var saleItemId = sale.Items[0].Id;

        var stockBefore = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();

        var createReturn = await _client.PostAsJsonAsync("/api/salesreturns", new
        {
            returnNumber = $"SR-MVC-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 8, returnReason = 1 } }
        });
        createReturn.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createReturn.Content.ReadFromJsonAsync<SalesReturnResponse>())!;

        var list = await _client.GetAsync($"/api/salesreturns?page=1&pageSize=10&search={suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);

        var details = await _client.GetAsync($"/api/salesreturns/{created.Id}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);

        var stockAfter = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stockAfter!.TotalRemainingQuantity.Should().Be(stockBefore!.TotalRemainingQuantity + 8);
    }

    [Fact]
    public async Task PurchaseReturnEndpoints_SupportCreateAndHistory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 100);
        var purchaseItemId = purchase.Items[0].Id;

        var stockBefore = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();

        var createReturn = await _client.PostAsJsonAsync("/api/purchasereturns", new
        {
            returnNumber = $"PR-MVC-{suffix}",
            purchaseId = purchase.Id,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 15, returnReason = 3 } }
        });
        createReturn.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await createReturn.Content.ReadFromJsonAsync<PurchaseReturnResponse>())!;

        var list = await _client.GetAsync($"/api/purchasereturns?page=1&pageSize=10&search={suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);

        var details = await _client.GetAsync($"/api/purchasereturns/{created.Id}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);

        var stockAfter = await (await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<StockResponse>();
        stockAfter!.TotalRemainingQuantity.Should().Be(stockBefore!.TotalRemainingQuantity - 15);
    }
}

internal sealed class SalesReturnResponse
{
    public Guid Id { get; set; }

    public decimal TotalRefund { get; set; }
}

internal sealed class PurchaseReturnResponse
{
    public Guid Id { get; set; }

    public decimal TotalAmount { get; set; }
}
