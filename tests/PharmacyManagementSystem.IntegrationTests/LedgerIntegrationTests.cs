using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Dashboard;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Application.Common.Models.Reports;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class LedgerIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public LedgerIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CreditSale_CreatesCustomerBalance()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        var sale = await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        sale.PaymentStatus.Should().Be(PaymentStatus.Unpaid);

        var balance = await GetCustomerBalanceAsync(customerId);
        balance.Should().Be(50m);
    }

    [Fact]
    public async Task CustomerPayment_ReducesBalance()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        var payment = await RecordCustomerPaymentAsync(customerId, "CPAY-REDUCE-1", 20m);
        payment.OutstandingAfterPayment.Should().Be(30m);

        var balance = await GetCustomerBalanceAsync(customerId);
        balance.Should().Be(30m);
    }

    [Fact]
    public async Task CustomerPayment_PartialPayment_LeavesRemainingBalance()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 4, salePrice: 25m);

        await RecordCustomerPaymentAsync(customerId, "CPAY-PARTIAL-1", 50m);

        var balance = await GetCustomerBalanceAsync(customerId);
        balance.Should().Be(50m);
    }

    [Fact]
    public async Task CustomerPayment_FullPayment_ClearsBalance()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        await RecordCustomerPaymentAsync(customerId, "CPAY-FULL-1", 50m);

        var balance = await GetCustomerBalanceAsync(customerId);
        balance.Should().Be(0m);
    }

    [Fact]
    public async Task SalesReturn_UpdatesCustomerBalance_ForCreditSale()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var sale = await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 25m, quantity: 4, salePrice: 25m, suffix: suffix);

        sale.TotalAmount.Should().Be(100m);
        sale.PaymentStatus.Should().Be(PaymentStatus.PartiallyPaid);
        (await GetCustomerBalanceAsync(customerId)).Should().Be(75m);

        var saleDetails = await _client.GetFromJsonAsync<SaleDto>($"/api/sales/{sale.Id}");
        var saleItemId = saleDetails!.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/sales-returns", new
        {
            returnNumber = $"SR-LED-{suffix}",
            saleId = sale.Id,
            returnDate = DateTime.UtcNow,
            items = new[] { new { saleItemId, quantity = 2, returnReason = (int)ReturnReason.CustomerReturned } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        (await GetCustomerBalanceAsync(customerId)).Should().Be(25m);
    }

    [Fact]
    public async Task CreditPurchase_CreatesSupplierPayable()
    {
        var (_, _, supplierId) = await SeedStockAsync(paymentStatus: PaymentStatus.Unpaid);

        var balance = await GetSupplierBalanceAsync(supplierId);
        balance.Should().Be(1000m);
    }

    [Fact]
    public async Task SupplierPayment_ReducesPayable()
    {
        var (_, _, supplierId) = await SeedStockAsync(paymentStatus: PaymentStatus.Unpaid);

        var payment = await RecordSupplierPaymentAsync(supplierId, "SPAY-REDUCE-1", 400m);
        payment.PayableAfterPayment.Should().Be(600m);

        (await GetSupplierBalanceAsync(supplierId)).Should().Be(600m);
    }

    [Fact]
    public async Task SupplierPayment_PartialPayment_LeavesRemainingPayable()
    {
        var (_, _, supplierId) = await SeedStockAsync(paymentStatus: PaymentStatus.Unpaid);

        await RecordSupplierPaymentAsync(supplierId, "SPAY-PARTIAL-1", 250m);

        (await GetSupplierBalanceAsync(supplierId)).Should().Be(750m);
    }

    [Fact]
    public async Task SupplierPayment_FullPayment_ClearsPayable()
    {
        var (_, _, supplierId) = await SeedStockAsync(paymentStatus: PaymentStatus.Unpaid);

        await RecordSupplierPaymentAsync(supplierId, "SPAY-FULL-1", 1000m);

        (await GetSupplierBalanceAsync(supplierId)).Should().Be(0m);
    }

    [Fact]
    public async Task PurchaseReturn_UpdatesSupplierBalance()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var (_, medicineId, supplierId) = await SeedStockAsync(suffix, paymentStatus: PaymentStatus.Unpaid, quantity: 100);
        var purchase = await GetLatestPurchaseAsync(suffix);

        var purchaseDetails = await _client.GetFromJsonAsync<PurchaseDetailResponse>($"/api/purchases/{purchase.Id}");
        var purchaseItemId = purchaseDetails!.Items[0].Id;

        var returnResponse = await _client.PostAsJsonAsync("/api/purchase-returns", new
        {
            returnNumber = $"PR-LED-{suffix}",
            purchaseId = purchase.Id,
            returnDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            items = new[] { new { purchaseItemId, quantity = 10, returnReason = (int)ReturnReason.Other, notes = "Supplier credit" } }
        });
        returnResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        (await GetSupplierBalanceAsync(supplierId)).Should().Be(900m);
    }

    [Fact]
    public async Task CustomerPayment_InvalidAmount_Rejected()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        var response = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = "CPAY-INVALID-1",
            amount = 0m,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow
        });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var overpay = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = "CPAY-INVALID-2",
            amount = 9999m,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow
        });
        overpay.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CustomerPayment_DuplicateIdempotencyKey_ReturnsExistingResult()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        var key = Guid.NewGuid().ToString();
        var first = await RecordCustomerPaymentAsync(customerId, "CPAY-DUP-1", 20m, key);
        var second = await RecordCustomerPaymentAsync(customerId, "CPAY-DUP-OTHER", 20m, key);

        second.Id.Should().Be(first.Id);
        (await GetCustomerBalanceAsync(customerId)).Should().Be(30m);
    }

    [Fact]
    public async Task CustomerPayment_UnauthorizedRole_Rejected()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"cashier{suffix}@test.local";
        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = "Cashier@123",
            firstName = "Test",
            lastName = "Cashier",
            role = Roles.Cashier
        });
        register.EnsureSuccessStatusCode();

        var cashierClient = _factory.CreateClient();
        var token = await PharmacyWebApplicationFactory.LoginAsync(cashierClient, email, "Cashier@123");
        cashierClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await cashierClient.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = "CPAY-UNAUTH-1",
            amount = 10m,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow
        });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CustomerPayment_OverpaymentRejected_BalanceUnchanged()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 2, salePrice: 25m);

        var before = await GetCustomerBalanceAsync(customerId);
        before.Should().Be(50m);

        var response = await _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = $"CPAY-ROLLBACK-{Guid.NewGuid():N}"[..32],
            amount = 999m,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow
        });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await GetCustomerBalanceAsync(customerId)).Should().Be(before);
    }

    [Fact]
    public async Task CustomerPayment_AuditLogCreated()
    {
        var (customerId, medicineId, _) = await SeedStockAsync();
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 1, salePrice: 20m);

        await RecordCustomerPaymentAsync(customerId, "CPAY-AUDIT-1", 20m);

        var audit = await _client.GetFromJsonAsync<AuditLogListResponse>("/api/auditlogs?page=1&pageSize=20");
        audit!.Items.Should().Contain(entry =>
            entry.Action == (int)AuditAction.CustomerPaymentRecorded &&
            entry.EntityName == "CustomerAccountPayment");
    }

    [Fact]
    public async Task DashboardTotals_MatchLedgerTotals()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        var saleMedicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix + "s");
        var purchaseMedicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix + "p");
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);

        await CreateUnpaidPurchaseAsync(suffix, purchaseMedicineId, supplierId, quantity: 50);
        await CreateCreditSaleAsync(customerId, saleMedicineId, amountReceived: 0m, quantity: 2, salePrice: 25m, suffix: suffix);

        await RecordCustomerPaymentAsync(customerId, $"CPAY-DASH-{suffix}", 10m);
        await RecordSupplierPaymentAsync(supplierId, $"SPAY-DASH-{suffix}", 100m);

        (await GetCustomerBalanceAsync(customerId)).Should().Be(40m);
        (await GetSupplierBalanceAsync(supplierId)).Should().Be(400m);

        var dashboard = await _client.GetFromJsonAsync<DashboardSummaryDto>("/api/dashboard/summary");
        dashboard!.TodayCustomerPayments.Should().BeGreaterThan(0m);
        dashboard.TodaySupplierPayments.Should().BeGreaterThan(0m);

        var customerOutstanding = await _client.GetFromJsonAsync<OutstandingReportResultDto>(
            $"/api/reports/customer-outstanding?search=Customer {suffix}&page=1&pageSize=10");
        customerOutstanding!.Items.Items.Should().ContainSingle(item =>
            item.PartyId == customerId && item.CurrentBalance == 40m);

        var supplierOutstanding = await _client.GetFromJsonAsync<OutstandingReportResultDto>(
            $"/api/reports/supplier-outstanding?search=Supplier {suffix}&page=1&pageSize=10");
        supplierOutstanding!.Items.Items.Should().ContainSingle(item =>
            item.PartyId == supplierId && item.CurrentBalance == 400m);
    }

    [Fact]
    public async Task Reports_MatchLedgerTotals()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var customerId = await TestDataFactory.CreateCustomerAsync(_client, suffix);
        var medicineId = await TestDataFactory.CreateMedicineAsync(_client, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_client, suffix);

        await CreateUnpaidPurchaseAsync(suffix, medicineId, supplierId, quantity: 30);
        await CreateCreditSaleAsync(customerId, medicineId, amountReceived: 0m, quantity: 3, salePrice: 20m, suffix: suffix);

        (await GetCustomerBalanceAsync(customerId)).Should().Be(60m);
        (await GetSupplierBalanceAsync(supplierId)).Should().Be(300m);

        var customerOutstanding = await _client.GetFromJsonAsync<OutstandingReportResultDto>(
            $"/api/reports/customer-outstanding?search=Customer {suffix}&page=1&pageSize=50");
        customerOutstanding!.Items.Items.Should().ContainSingle(item =>
            item.PartyId == customerId && item.CurrentBalance == 60m);
        customerOutstanding.TotalOutstanding.Should().BeGreaterThanOrEqualTo(60m);

        var supplierOutstanding = await _client.GetFromJsonAsync<OutstandingReportResultDto>(
            $"/api/reports/supplier-outstanding?search=Supplier {suffix}&page=1&pageSize=50");
        supplierOutstanding!.Items.Items.Should().ContainSingle(item =>
            item.PartyId == supplierId && item.CurrentBalance == 300m);
        supplierOutstanding.TotalOutstanding.Should().BeGreaterThanOrEqualTo(300m);

        var customerLedger = await _client.GetFromJsonAsync<LedgerReportResultDto>(
            $"/api/reports/customer-ledger?search=CR-{suffix}&page=1&pageSize=50");
        customerLedger!.TotalDebits.Should().Be(60m);

        var supplierLedger = await _client.GetFromJsonAsync<LedgerReportResultDto>(
            $"/api/reports/supplier-ledger?search=PUR-U-{suffix}&page=1&pageSize=50");
        supplierLedger!.TotalCredits.Should().Be(300m);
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
            await CreateUnpaidPurchaseAsync(suffix, medicineId, supplierId, quantity);
        }

        return (customerId, medicineId, supplierId);
    }

    private async Task CreateUnpaidPurchaseAsync(string suffix, Guid medicineId, Guid supplierId, int quantity)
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

    private async Task<SaleDto> CreateCreditSaleAsync(
        Guid customerId,
        Guid medicineId,
        decimal amountReceived,
        int quantity,
        decimal salePrice,
        string? suffix = null)
    {
        suffix ??= Guid.NewGuid().ToString("N")[..8];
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

    private Task<CustomerPaymentDto> RecordCustomerPaymentAsync(
        Guid customerId,
        string paymentNumber,
        decimal amount,
        string? idempotencyKey = null)
    {
        var uniqueNumber = $"P-{Guid.NewGuid():N}"[..32];
        return _client.PostAsJsonAsync($"/api/customers/{customerId}/payments", new
        {
            paymentNumber = uniqueNumber,
            amount,
            paymentMethod = (int)PaymentMethod.Cash,
            paymentDate = DateTime.UtcNow,
            idempotencyKey
        }).ContinueWith(async task =>
        {
            var response = await task;
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<CustomerPaymentDto>())!;
        }).Unwrap();
    }

    private Task<SupplierPaymentDto> RecordSupplierPaymentAsync(
        Guid supplierId,
        string paymentNumber,
        decimal amount,
        string? idempotencyKey = null)
    {
        var uniqueNumber = $"P-{Guid.NewGuid():N}"[..32];
        return _client.PostAsJsonAsync($"/api/suppliers/{supplierId}/payments", new
        {
            paymentNumber = uniqueNumber,
            amount,
            paymentMethod = (int)PaymentMethod.BankTransfer,
            paymentDate = DateTime.UtcNow,
            transactionReference = "TXN-TEST",
            idempotencyKey
        }).ContinueWith(async task =>
        {
            var response = await task;
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<SupplierPaymentDto>())!;
        }).Unwrap();
    }

    private async Task<decimal> GetCustomerBalanceAsync(Guid customerId)
    {
        var response = await _client.GetAsync($"/api/customers/{customerId}/balance");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<decimal>();
    }

    private async Task<decimal> GetSupplierBalanceAsync(Guid supplierId)
    {
        var response = await _client.GetAsync($"/api/suppliers/{supplierId}/balance");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<decimal>();
    }

    private async Task<PurchaseResponse> GetLatestPurchaseAsync(string suffix)
    {
        var list = await _client.GetFromJsonAsync<PagedResult<PurchaseListItem>>("/api/purchases?page=1&pageSize=5&search=" + suffix);
        return new PurchaseResponse { Id = list!.Items[0].Id, Items = [] };
    }

    private sealed class PurchaseDetailResponse
    {
        public Guid Id { get; set; }

        public List<PurchaseItemResponse> Items { get; set; } = [];
    }

    private sealed class PurchaseListItem
    {
        public Guid Id { get; set; }
    }
}
