using System.Net;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Categories;
using PharmacyManagementSystem.Application.Common.Models.Companies;
using PharmacyManagementSystem.Application.Common.Models.Customers;
using PharmacyManagementSystem.Application.Common.Models.Suppliers;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies master-data API endpoints consumed by the MVC Categories, Companies, Suppliers, and Customers modules.
/// </summary>
[Collection("Integration")]
public sealed class MasterDataMvcEndpointsIntegrationTests
{
    private readonly HttpClient _client;

    public MasterDataMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CategoryEndpoints_SupportCrudWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var create = await _client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest
        {
            Name = $"Cat {suffix}",
            Description = "Test category",
            IsActive = true
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await create.Content.ReadFromJsonAsync<CategoryDto>())!;

        var list = await _client.GetAsync($"/api/categories?page=1&pageSize=10&search={suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);

        var update = await _client.PutAsJsonAsync($"/api/categories/{created.Id}", new UpdateCategoryRequest
        {
            Name = $"Cat Updated {suffix}",
            Description = "Updated",
            IsActive = false
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        var reactivate = await _client.PutAsJsonAsync($"/api/categories/{created.Id}", new UpdateCategoryRequest
        {
            Name = $"Cat Updated {suffix}",
            Description = "Updated",
            IsActive = true
        });
        reactivate.StatusCode.Should().Be(HttpStatusCode.OK);

        var delete = await _client.DeleteAsync($"/api/categories/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CompanyEndpoints_SupportCrudWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var create = await _client.PostAsJsonAsync("/api/companies", new CreateCompanyRequest
        {
            Name = $"Co {suffix}",
            Phone = "03001234567",
            Email = $"co{suffix}@test.local",
            Address = "123 Test Street",
            IsActive = true
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await create.Content.ReadFromJsonAsync<CompanyDto>())!;

        var details = await _client.GetAsync($"/api/companies/{created.Id}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);

        var update = await _client.PutAsJsonAsync($"/api/companies/{created.Id}", new UpdateCompanyRequest
        {
            Name = $"Co Updated {suffix}",
            Phone = "03007654321",
            Email = created.Email,
            Address = created.Address,
            IsActive = false
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        var delete = await _client.DeleteAsync($"/api/companies/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SupplierEndpoints_SupportCrudWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var create = await _client.PostAsJsonAsync("/api/suppliers", new CreateSupplierRequest
        {
            Name = $"Sup {suffix}",
            Phone = "03001112222",
            Email = $"sup{suffix}@test.local",
            Address = "Vendor Road",
            IsActive = true
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await create.Content.ReadFromJsonAsync<SupplierDto>())!;

        var list = await _client.GetAsync($"/api/suppliers?page=1&pageSize=10&search={suffix}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        var paged = (await list.Content.ReadFromJsonAsync<PagedResult<SupplierDto>>())!;
        paged.Items.Should().Contain(s => s.Id == created.Id);

        var delete = await _client.DeleteAsync($"/api/suppliers/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CustomerEndpoints_SupportCrudWorkflow()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var create = await _client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            Name = $"Cust {suffix}",
            Phone = "03009998888",
            Email = $"cust{suffix}@test.local",
            Address = "Customer Lane",
            IsActive = true
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await create.Content.ReadFromJsonAsync<CustomerDto>())!;

        var update = await _client.PutAsJsonAsync($"/api/customers/{created.Id}", new UpdateCustomerRequest
        {
            Name = created.Name,
            Phone = created.Phone,
            Email = created.Email,
            Address = "Updated Address",
            IsActive = true
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        var delete = await _client.DeleteAsync($"/api/customers/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
