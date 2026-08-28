using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Security hardening integration tests covering authorization, financial integrity, and auth boundaries.
/// </summary>
[Collection("Integration")]
public sealed class SecurityIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _adminClient;

    public SecurityIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _adminClient = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task Api_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/medicines?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = "unauth@test.local",
            Password = "SecurePass@123",
            FirstName = "Unauth",
            LastName = "User",
            Role = Roles.Cashier
        });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsBadRequest()
    {
        var response = await _adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = $"weak{Guid.NewGuid():N}@test.local",
            Password = "short",
            FirstName = "Weak",
            LastName = "Password",
            Role = Roles.Cashier
        });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cashier_CannotAccessUserManagement()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/users?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotAccessAuditLogs()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/auditlogs?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotRefundPayment()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_adminClient, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_adminClient, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_adminClient, suffix);
        await TestDataFactory.CreatePurchaseAsync(_adminClient, suffix, medicineId, supplierId, quantity: 10, salePrice: 20m);

        var saleResponse = await _adminClient.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"INV-SEC-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0,
            tax = 0,
            items = new[] { new { medicineId, quantity = 2 } },
            payment = new { paymentMethod = (int)PaymentMethod.Cash, amountReceived = 40m }
        });
        saleResponse.EnsureSuccessStatusCode();
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleDto>();

        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var refundResponse = await cashierClient.PostAsJsonAsync(
            $"/api/sales/{sale!.Id}/payments/refund",
            new { amount = 10m, reason = "Security test" });
        refundResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotCreatePurchase()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_adminClient, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_adminClient, suffix);

        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.PostAsJsonAsync("/api/purchases", new
        {
            invoiceNumber = $"PUR-SEC-{suffix}",
            supplierId,
            purchaseDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            discount = 0,
            paymentStatus = 1,
            items = new[]
            {
                new
                {
                    medicineId,
                    batchNumber = $"B-{suffix}",
                    expiryDate = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                    quantity = 10,
                    purchasePrice = 10m,
                    salePrice = 20m
                }
            }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotListPurchases()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/purchases?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotAdjustInventory()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_adminClient, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_adminClient, suffix);
        var purchase = await TestDataFactory.CreatePurchaseAsync(_adminClient, suffix, medicineId, supplierId);
        var batchId = purchase.Items[0].MedicineBatchId;

        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.PostAsJsonAsync("/api/inventory/adjustments", new
        {
            medicineBatchId = batchId,
            quantityChange = 1,
            reason = "Security test"
        });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotAccessProfitReport()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/reports/profit?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotAccessCashReconciliation()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.GetAsync("/api/reports/cash-summary");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cashier_CannotCreateMedicineBatch()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_adminClient, suffix);

        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _adminClient, Roles.Cashier);

        var response = await cashierClient.PostAsJsonAsync($"/api/medicines/{medicineId}/batches", new
        {
            batchNumber = $"B-SEC-{suffix}",
            expiryDate = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
            quantity = 10,
            purchasePrice = 10m,
            salePrice = 20m
        });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_CannotAssignSuperAdminRole()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var adminEmail = $"admin{suffix}@security.test";

        var registerAdmin = await _adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = adminEmail,
            Password = "SecurePass@123",
            FirstName = "Test",
            LastName = "Admin",
            Role = Roles.Admin
        });
        registerAdmin.EnsureSuccessStatusCode();

        var targetEmail = $"target{suffix}@security.test";
        var registerTarget = await _adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = targetEmail,
            Password = "SecurePass@123",
            FirstName = "Target",
            LastName = "User",
            Role = Roles.Cashier
        });
        registerTarget.EnsureSuccessStatusCode();
        var target = await registerTarget.Content.ReadFromJsonAsync<PharmacyManagementSystem.Application.Common.Models.Auth.AuthResponse>();

        using var adminClient = _factory.CreateClient();
        var adminToken = await PharmacyWebApplicationFactory.LoginAsync(adminClient, adminEmail, "SecurePass@123");
        adminClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);

        var update = await adminClient.PutAsJsonAsync($"/api/users/{target!.User.Id}", new UpdateUserRequest
        {
            FirstName = "Target",
            LastName = "User",
            IsActive = true,
            Role = Roles.SuperAdmin
        });

        update.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Admin_CannotRegisterSuperAdminUser()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var adminEmail = $"adminreg{suffix}@security.test";

        var registerAdmin = await _adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = adminEmail,
            Password = "SecurePass@123",
            FirstName = "Test",
            LastName = "Admin",
            Role = Roles.Admin
        });
        registerAdmin.EnsureSuccessStatusCode();

        using var adminClient = _factory.CreateClient();
        var adminToken = await PharmacyWebApplicationFactory.LoginAsync(adminClient, adminEmail, "SecurePass@123");
        adminClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", adminToken);

        var response = await adminClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = $"super{suffix}@security.test",
            Password = "SecurePass@123",
            FirstName = "Fake",
            LastName = "SuperAdmin",
            Role = Roles.SuperAdmin
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateSale_UsesServerCalculatedTotal_NotClientPrice()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var medicineId = await TestDataFactory.CreateMedicineAsync(_adminClient, suffix);
        var supplierId = await TestDataFactory.CreateSupplierAsync(_adminClient, suffix);
        var customerId = await TestDataFactory.CreateCustomerAsync(_adminClient, suffix);
        await TestDataFactory.CreatePurchaseAsync(_adminClient, suffix, medicineId, supplierId, quantity: 10, salePrice: 25m);

        var response = await _adminClient.PostAsJsonAsync("/api/sales", new
        {
            invoiceNumber = $"INV-PRICE-{suffix}",
            customerId,
            saleDate = DateTime.UtcNow,
            discount = 0,
            tax = 0,
            items = new[] { new { medicineId, quantity = 2 } },
            payment = new { paymentMethod = (int)PaymentMethod.Cash, amountReceived = 50m }
        });
        response.EnsureSuccessStatusCode();

        var sale = await response.Content.ReadFromJsonAsync<SaleDto>();
        sale!.TotalAmount.Should().Be(50m);
    }

    [Fact]
    public async Task GetById_InvalidGuid_ReturnsNotFound()
    {
        var response = await _adminClient.GetAsync($"/api/medicines/{Guid.Empty}");
        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_InvalidCredentials_DoesNotExposeStackTrace()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "superadmin@pharmacy.local",
            password = "WrongPassword1!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("stackTrace");
        body.Should().NotContain(" at ");
    }
}
