using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class ReconciliationIntegrationTests
{
    private readonly HttpClient _client;

    public ReconciliationIntegrationTests(PharmacyWebApplicationFactory factory) => _client = factory.AuthenticatedClient;

    [Fact]
    public async Task SalesReconciliation_MatchesGrossMinusReturns()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix, salePrice: 50m);

        await CreateCashSaleAsync(customerId, medicineId, quantity: 2, salePrice: 50m, suffix);

        var result = await GetAsync<SalesReconciliationResultDto>(
            $"api/reports/sales-reconciliation?datePreset={(int)DashboardDatePreset.Today}&search=CS-{suffix}");

        result.GrossSales.Should().BeGreaterThan(0m);
        result.NetSales.Should().Be(result.GrossSales - result.SalesReturns);
        result.NetSalesCheck.IsReconciled.Should().BeTrue();
        result.GrossProfit.Should().Be(result.NetSales - result.CostOfGoodsSold);
    }

    [Fact]
    public async Task SalesReturn_ReconciliationReducesNetSales()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var sale = await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 25m, quantity: 4, salePrice: 25m, suffix);

        var saleDetails = await _client.GetFromJsonAsync<SaleDto>($"/api/sales/{sale.Id}");
        var saleItemId = saleDetails!.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-REC-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 1, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var result = await GetAsync<SalesReconciliationResultDto>(
            $"api/reports/sales-reconciliation?datePreset={(int)DashboardDatePreset.Today}&search=CR-{suffix}");

        result.SalesReturns.Should().BeGreaterThan(0m);
        result.NetSales.Should().Be(result.GrossSales - result.SalesReturns);
    }

    [Fact]
    public async Task PaymentReconciliation_TotalSalesEqualsPaymentBreakdown()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        await CreateCashSaleAsync(customerId, medicineId, quantity: 2, salePrice: 30m, suffix);

        var result = await GetAsync<PaymentReconciliationResultDto>(
            $"api/reports/payment-reconciliation?datePreset={(int)DashboardDatePreset.Today}&search=CS-{suffix}");

        result.PaymentTotalsCheck.IsReconciled.Should().BeTrue();
        (result.CashPayments + result.CardPayments + result.BankPayments + result.CreditSales)
            .Should().Be(result.TotalSales);
    }

    [Fact]
    public async Task CreditSale_CustomerReconciliationMatchesLedger()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m, suffix);

        var result = await GetAsync<CustomerReconciliationResultDto>(
            $"api/reports/customer-reconciliation?search=Customer {suffix}");

        var line = result.Lines.Should().ContainSingle(item => item.CustomerId == customerId).Subject;
        line.Status.Should().Be(ReconciliationStatus.Reconciled);
        line.LedgerOutstanding.Should().Be(50m);
        result.OutstandingCheck.IsReconciled.Should().BeTrue();
    }

    [Fact]
    public async Task CustomerPayment_ReconciliationUpdatesOutstanding()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 4, salePrice: 25m, suffix);
        await RecordCustomerPaymentAsync(customerId, 50m);

        var result = await GetAsync<CustomerReconciliationResultDto>(
            $"api/reports/customer-reconciliation?search=Customer {suffix}");

        var line = result.Lines.Single(item => item.CustomerId == customerId);
        line.CustomerPayments.Should().Be(50m);
        line.LedgerOutstanding.Should().Be(50m);
        line.Status.Should().Be(ReconciliationStatus.Reconciled);
    }

    [Fact]
    public async Task CreditPurchase_SupplierReconciliationMatchesLedger()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (_, medicineId, supplierId) = await SeedStockAsync(suffix, PaymentStatus.Unpaid);

        var result = await GetAsync<SupplierReconciliationResultDto>(
            $"api/reports/supplier-reconciliation?search=Supplier {suffix}");

        var line = result.Lines.Should().ContainSingle(item => item.SupplierId == supplierId).Subject;
        line.LedgerPayable.Should().Be(1000m);
        line.Status.Should().Be(ReconciliationStatus.Reconciled);
    }

    [Fact]
    public async Task SupplierPayment_ReconciliationReducesPayable()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (_, _, supplierId) = await SeedStockAsync(suffix, PaymentStatus.Unpaid);
        await RecordSupplierPaymentAsync(supplierId, 400m);

        var result = await GetAsync<SupplierReconciliationResultDto>(
            $"api/reports/supplier-reconciliation?search=Supplier {suffix}");

        var line = result.Lines.Single(item => item.SupplierId == supplierId);
        line.SupplierPayments.Should().Be(400m);
        line.LedgerPayable.Should().Be(600m);
    }

    [Fact]
    public async Task PurchaseReturn_SupplierReconciliationAdjustsPayable()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (_, _, supplierId) = await SeedStockAsync(suffix, PaymentStatus.Unpaid, quantity: 100);
        var purchaseList = await _client.GetFromJsonAsync<PagedResult<PurchaseListItem>>($"/api/purchases?page=1&pageSize=5&search={suffix}");
        purchaseList!.Items.Should().NotBeEmpty();
        var purchaseId = purchaseList.Items[0].Id;
        var purchaseDetails = await _client.GetFromJsonAsync<PurchaseDetailResponse>($"/api/purchases/{purchaseId}");
        var purchaseItemId = purchaseDetails!.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/purchase-returns", new
        {
            returnNumber = $"PR-REC-{suffix}",
            purchaseId,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 10, returnReason = (int)ReturnReason.Other, notes = "Supplier credit" } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var balance = await _client.GetFromJsonAsync<decimal>($"/api/suppliers/{supplierId}/balance");
        balance.Should().Be(900m);

        var result = await GetAsync<SupplierReconciliationResultDto>(
            $"api/reports/supplier-reconciliation?search=Supplier {suffix}");

        result.Lines.Single(item => item.SupplierId == supplierId).LedgerPayable.Should().Be(900m);
    }

    [Fact]
    public async Task InventoryValue_UsesBatchCostData()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await SeedStockAsync(suffix, quantity: 20);

        var result = await GetAsync<InventoryValueReportResultDto>("api/reports/inventory-value");

        result.TotalUnits.Should().BeGreaterThan(0);
        result.InventoryCostValue.Should().BeGreaterThan(0m);
        result.PotentialSalesValue.Should().BeGreaterThan(0m);
        result.BatchQuantityCheck.IsReconciled.Should().BeTrue();
    }

    [Fact]
    public async Task ProfitCalculation_ReturnsChartPoints()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        await CreateCashSaleAsync(customerId, medicineId, quantity: 2, salePrice: 40m, suffix);

        var result = await GetAsync<ProfitReconciliationResultDto>(
            $"api/reports/profit-analysis?datePreset={(int)DashboardDatePreset.Today}&profitGroupBy=0");

        result.Revenue.Should().BeGreaterThan(0m);
        result.NetProfit.Should().Be(result.GrossProfit - result.SalesReturns);
        result.ChartPoints.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CashSummary_ExpectedClosingUsesCashFlows()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        await CreateCashSaleAsync(customerId, medicineId, quantity: 1, salePrice: 100m, suffix);

        var result = await GetAsync<CashSummaryResultDto>(
            $"api/reports/cash-summary?datePreset={(int)DashboardDatePreset.Today}");

        result.ExpectedClosingCash.Should().Be(result.CashSales + result.CustomerCashPayments - result.Refunds);
    }

    [Fact]
    public async Task CashReconciliation_RecordsAuditWhenDifferenceExists()
    {
        var result = await _client.PostAsJsonAsync("/api/reports/cash-summary/reconcile", new
        {
            reportDate = DateOnly.FromDateTime(DateTime.UtcNow),
            actualClosingCash = 500m,
            notes = "Test close"
        });
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await result.Content.ReadFromJsonAsync<RecordCashReconciliationResultDto>();
        body!.Summary.CashDifference.Should().NotBeNull();
    }

    [Fact]
    public async Task DateFilter_ExcludesOutsideRangeSales()
    {
        var result = await GetAsync<SalesReconciliationResultDto>(
            "api/reports/sales-reconciliation?fromDate=2020-01-01&toDate=2020-01-31&datePreset=7");

        result.GrossSales.Should().Be(0m);
        result.NetSales.Should().Be(0m);
    }

    [Fact]
    public async Task EmptyData_ReturnsZeroTotalsWithoutErrors()
    {
        var result = await GetAsync<SalesReconciliationResultDto>(
            "api/reports/sales-reconciliation?search=NONEXISTENT-RECON-XYZ&datePreset=0");

        result.GrossSales.Should().Be(0m);
        result.NetSalesCheck.IsReconciled.Should().BeTrue();
    }

    [Fact]
    public async Task RefundHandling_ReducesPaymentReconciliationTotals()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (customerId, medicineId, _) = await SeedStockAsync(suffix);
        var sale = await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 100m, quantity: 4, salePrice: 25m, suffix);

        var saleDetails = await _client.GetFromJsonAsync<SaleDto>($"/api/sales/{sale.Id}");
        var saleItemId = saleDetails!.Items[0].Id;

        await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-REF-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 1, returnReason = (int)ReturnReason.DamagedMedicine } }
        });

        var result = await GetAsync<PaymentReconciliationResultDto>(
            $"api/reports/payment-reconciliation?datePreset={(int)DashboardDatePreset.Today}&search=CR-{suffix}");

        result.Refunds.Should().BeGreaterThan(0m);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        var response = await _client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<(Guid CustomerId, Guid MedicineId, Guid SupplierId)> SeedStockAsync(
        string? suffix = null,
        PaymentStatus paymentStatus = PaymentStatus.Paid,
        int quantity = 100,
        decimal salePrice = 25m)
    {
        suffix ??= Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);

        if (paymentStatus == PaymentStatus.Paid)
        {
            await TestDataFactory.CreatePurchaseAsync(_client, suffix, medicineId, supplierId, quantity, salePrice: salePrice);
        }
        else
        {
            var response = await _client.PostAsJsonAsync("/api/purchases", new
            {
                invoiceNumber = $"PUR-U-{suffix}",
                supplierId,
                purchaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                discount = 0,
                paymentStatus = (int)PaymentStatus.Unpaid,
                items = new[]
                {
                    new
                    {
                        medicineId,
                        batchNumber = $"B-U-{suffix}",
                        expiryDate = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                        quantity,
                        purchasePrice = 10m,
                        salePrice = 20m
                    }
                }
            });
            response.EnsureSuccessStatusCode();
        }

        return (customerId, medicineId, supplierId);
    }

    private async Task<SaleDto> CreateCashSaleAsync(
        Guid customerId,
        Guid medicineId,
        int quantity,
        decimal salePrice,
        string suffix)
    {
        var response = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"CS-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0,
            tax = 0,
            items = new[] { new { medicineId, quantity } },
            payment = new { paymentMethod = (int)PaymentMethod.Cash, amountReceived = quantity * salePrice }
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SaleDto>())!;
    }

    private async Task<SaleDto> CreateCreditSaleAsync(
        Guid customerId,
        Guid medicineId,
        decimal amountReceived,
        int quantity,
        decimal salePrice,
        string suffix)
    {
        var stockSuffix = Guid.NewGuid().ToString("N")[..8];
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, stockSuffix);
        await TestDataFactory.CreatePurchaseAsync(_client, stockSuffix, medicineId, supplierId, quantity: 100, salePrice: salePrice);

        var response = await _client.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"CR-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0,
            tax = 0,
            items = new[] { new { medicineId, quantity } },
            payment = new { paymentMethod = (int)PaymentMethod.Credit, amountReceived }
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SaleDto>())!;
    }

    private async Task RecordCustomerPaymentAsync(Guid customerId, decimal amount)
    {
        var response = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = $"P-{Guid.NewGuid():N}"[..32],
            amount,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow
        });
        response.EnsureSuccessStatusCode();
    }

    private async Task RecordSupplierPaymentAsync(Guid supplierId, decimal amount)
    {
        var response = await _client.PostAsJsonAsync($"/api/suppliers/{supplierId}/payments", new
        {
            paymentNumber = $"P-{Guid.NewGuid():N}"[..32],
            amount,
            paymentMethod = (int)PaymentMethod.BankTransfer,
            paymentDate = DateTime.UtcNow,
            transactionReference = "TXN-REC"
        });
        response.EnsureSuccessStatusCode();
    }

    private sealed class PurchaseListItem
    {
        public Guid Id { get; set; }
    }

    private sealed class PurchaseDetailResponse
    {
        public List<PurchaseItemResponse> Items { get; set; } = [];
    }

    private sealed class PurchaseItemResponse
    {
        public Guid Id { get; set; }
    }
}
