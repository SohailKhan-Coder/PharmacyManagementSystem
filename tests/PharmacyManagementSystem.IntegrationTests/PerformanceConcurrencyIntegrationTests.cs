using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class PerformanceConcurrencyIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PerformanceConcurrencyIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task ConcurrentSales_PreventOversellingStock()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 10, salePrice: 10m);

        var clientA = _factory.CreateClient();
        var clientB = _factory.CreateClient();
        var token = await PharmacyWebApplicationFactory.LoginAsync(_client, "superadmin@pharmacy.local", "SuperAdmin@123");
        clientA.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        clientB.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var taskA = clientA.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"PERF-A-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 1000m },
            items = new[] { new { medicineId, quantity = 7 } }
        });
        var taskB = clientB.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"PERF-B-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 1000m },
            items = new[] { new { medicineId, quantity = 6 } }
        });

        var responses = await Task.WhenAll(taskA, taskB);
        var successCount = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        successCount.Should().BeLessThanOrEqualTo(1);

        var stock = await GetStockAsync(medicineId);
        stock.SellableQuantity.Should().BeGreaterThanOrEqualTo(0);
        stock.SellableQuantity.Should().BeLessThanOrEqualTo(10);
    }

    [Fact]
    public async Task DuplicateSaleIdempotencyKey_ReturnsSameSale()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 20, salePrice: 10m);

        const string idempotencyKey = "perf-dup-sale-key-001";
        var payload = new
        {
            invoiceNumber = $"DUP-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            idempotencyKey,
            payment = new { paymentMethod = 0, amountReceived = 500m, idempotencyKey },
            items = new[] { new { medicineId, quantity = 2 } }
        };

        var first = await _client.PostAsJsonAsync("/api/sales", payload);
        var second = await _client.PostAsJsonAsync("/api/sales", payload);
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Created);

        var sale1 = await first.Content.ReadFromJsonAsync<SaleDto>();
        var sale2 = await second.Content.ReadFromJsonAsync<SaleDto>();
        sale1!.Id.Should().Be(sale2!.Id);
    }

    [Fact]
    public async Task ConcurrentCustomerPayments_IdempotencyPreventsDuplicate()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 20, salePrice: 10m);
        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"PAY-CREDIT-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = (int)PaymentMethod.Credit, amountReceived = 0m },
            items = new[] { new { medicineId, quantity = 5 } }
        });
        saleResponse.EnsureSuccessStatusCode();

        var idempotencyKey = $"pay-dup-{suffix}";
        var payload = new
        {
            paymentNumber = $"P-{suffix}",
            amount = 10m,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow,
            idempotencyKey,
            notes = "Concurrent payment test"
        };

        var first = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", payload);
        var second = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", payload);
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Created);

        var paymentA = await first.Content.ReadFromJsonAsync<CustomerPaymentDto>();
        var paymentB = await second.Content.ReadFromJsonAsync<CustomerPaymentDto>();
        paymentA!.Id.Should().Be(paymentB!.Id);
    }

    [Fact]
    public async Task LargeMedicineSearch_UsesServerSidePagination()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        for (var i = 0; i < 50; i++)
        {
            await TestDataFactory.CreateMedicineAsync(_client, $"{suffix}-{i:D3}");
        }

        var stopwatch = Stopwatch.StartNew();
        var response = await _client.GetAsync($"/api/medicines?page=1&pageSize=20&search={suffix}");
        stopwatch.Stop();

        response.EnsureSuccessStatusCode();
        var page = await response.Content.ReadFromJsonAsync<PagedResult<MedicineDto>>();
        page!.Items.Should().HaveCountLessThanOrEqualTo(20);
        page.TotalCount.Should().BeGreaterThanOrEqualTo(50);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000,
            "paginated medicine search should complete within 5 seconds for ~50 records in test DB");
    }

    [Fact]
    public async Task BarcodePosLookup_ReturnsSellableStockQuickly()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 15, salePrice: 12m);

        var medicine = await (await _client.GetAsync($"/api/medicines/{medicineId}"))
            .Content.ReadFromJsonAsync<MedicineDto>();

        var stopwatch = Stopwatch.StartNew();
        var response = await _client.GetAsync($"/api/medicines/barcode/{Uri.EscapeDataString(medicine!.Barcode)}/pos");
        stopwatch.Stop();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var lookup = await response.Content.ReadFromJsonAsync<MedicinePosLookupDto>();
        lookup!.SellableQuantity.Should().Be(15);
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(2000,
            "barcode POS lookup measured on test DB (not a production LAN guarantee)");
    }

    [Fact]
    public async Task InventoryStockEndpoint_ReturnsPagedResults()
    {
        var response = await _client.GetAsync("/api/inventory/stock?page=1&pageSize=10");
        response.EnsureSuccessStatusCode();

        var page = await response.Content.ReadFromJsonAsync<PagedResult<StockSummaryDto>>();
        page.Should().NotBeNull();
        page!.Page.Should().Be(1);
        page.PageSize.Should().Be(10);
        page.Items.Count.Should().BeLessThanOrEqualTo(10);
    }

    [Fact]
    public async Task DatabaseUnavailable_HealthCheckReturnsUnhealthy()
    {
        await using var unhealthyFactory = new UnhealthyDatabaseWebApplicationFactory();
        using var client = unhealthyFactory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task ApiUnavailable_MvcHealthServiceReportsUnavailable()
    {
        await using var factory = new UnavailableApiMvcWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var healthService = scope.ServiceProvider
            .GetRequiredService<PharmacyManagementSystem.Mvc.Services.ISystemHealthApiService>();

        var status = await healthService.GetStatusAsync();
        status.ApiStatus.Should().Be("Unavailable");
    }

    [Fact]
    public async Task ConcurrentReturns_PreventOverReturningQuantity()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity: 20, salePrice: 10m);

        var saleResponse = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"RET-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0m,
            tax = 0m,
            payment = new { paymentMethod = 0, amountReceived = 500m },
            items = new[] { new { medicineId, quantity = 5 } }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleDto>();
        var saleItemId = sale!.Items[0].Id;

        var returnPayload = new
        {
            returnNumber = $"SR-{suffix}-A",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 4, returnReason = 1 } }
        };
        var returnPayloadB = new
        {
            returnNumber = $"SR-{suffix}-B",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 4, returnReason = 1 } }
        };

        var taskA = _client.PostAsJsonAsync("/api/sales-returns", returnPayload);
        var taskB = _client.PostAsJsonAsync("/api/sales-returns", returnPayloadB);
        var responses = await Task.WhenAll(taskA, taskB);

        var successCount = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        successCount.Should().BeLessThanOrEqualTo(1, "cannot return more than sold quantity concurrently");
    }

    [Fact]
    public async Task LanStyleMultipleClients_CanAuthenticateIndependently()
    {
        var clientA = _factory.CreateClient();
        var clientB = _factory.CreateClient();

        var tokenA = await PharmacyWebApplicationFactory.LoginAsync(clientA, "superadmin@pharmacy.local", "SuperAdmin@123");
        var tokenB = await PharmacyWebApplicationFactory.LoginAsync(clientB, "superadmin@pharmacy.local", "SuperAdmin@123");

        clientA.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenA);
        clientB.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenB);

        var responseA = await clientA.GetAsync("/api/medicines?page=1&pageSize=5");
        var responseB = await clientB.GetAsync("/api/dashboard/summary?datePreset=0&chartRange=0&expiringWithinDays=30&recentCount=5&alertListLimit=10&topMedicinesLimit=10");

        responseA.StatusCode.Should().Be(HttpStatusCode.OK);
        responseB.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<MedicineStockDto> GetStockAsync(Guid medicineId)
    {
        var response = await _client.GetAsync($"/api/inventory/stock/medicines/{medicineId}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MedicineStockDto>())!;
    }
}
