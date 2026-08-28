using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

/// <summary>
/// Verifies user management and audit log API endpoints consumed by the MVC Administration modules.
/// </summary>
[Collection("Integration")]
public sealed class UsersAndAuditMvcEndpointsIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public UsersAndAuditMvcEndpointsIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task Users_ReturnsPagedList()
    {
        var response = await _client.GetAsync("/api/users?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<PagedUsersResponse>())!;
        result.Items.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Register_AndUpdateUser_AssignsRole()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"cashier{suffix}@test.local";

        var register = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = "Cashier@123",
            FirstName = "Test",
            LastName = "Cashier",
            Role = Roles.Cashier
        });
        register.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await register.Content.ReadFromJsonAsync<PharmacyManagementSystem.Application.Common.Models.Auth.AuthResponse>())!;

        var update = await _client.PutAsJsonAsync($"/api/users/{created.User.Id}", new UpdateUserRequest
        {
            FirstName = "Updated",
            LastName = "Cashier",
            IsActive = true,
            Role = Roles.Pharmacist
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = (await update.Content.ReadFromJsonAsync<UserListItemDto>())!;
        updated.Roles.Should().Contain(Roles.Pharmacist);
    }

    [Fact]
    public async Task Users_SearchByEmail_ReturnsMatches()
    {
        var response = await _client.GetAsync("/api/users?page=1&pageSize=10&search=superadmin");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<PagedUsersResponse>())!;
        result.Items.Should().Contain(user => user.Email.Contains("superadmin", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AuditLogs_ReturnsPagedResults()
    {
        var response = await _client.GetAsync("/api/auditlogs?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<PagedAuditLogsResponse>())!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task AuditLogs_FilterByAction_ReturnsResults()
    {
        var response = await _client.GetAsync($"/api/auditlogs?page=1&pageSize=10&action={(int)AuditAction.Login}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = (await response.Content.ReadFromJsonAsync<PagedAuditLogsResponse>())!;
        result.Items.Should().OnlyContain(log => log.Action == AuditAction.Login);
    }

    [Fact]
    public async Task AuditLogs_GetById_ReturnsEntry()
    {
        var list = await _client.GetAsync("/api/auditlogs?page=1&pageSize=1");
        list.EnsureSuccessStatusCode();
        var logs = (await list.Content.ReadFromJsonAsync<PagedAuditLogsResponse>())!;
        logs.Items.Should().NotBeEmpty();

        var details = await _client.GetAsync($"/api/auditlogs/{logs.Items[0].Id}");
        details.StatusCode.Should().Be(HttpStatusCode.OK);
        (await details.Content.ReadFromJsonAsync<AuditLogDto>())!.Id.Should().Be(logs.Items[0].Id);
    }

    [Fact]
    public async Task Users_ForbiddenForPharmacistRole()
    {
        using var pharmacistClient = _factory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"pharmacist{suffix}@test.local";

        var register = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email,
            Password = "Pharmacist@123",
            FirstName = "Test",
            LastName = "Pharmacist",
            Role = Roles.Pharmacist
        });
        register.EnsureSuccessStatusCode();

        var token = await PharmacyWebApplicationFactory.LoginAsync(pharmacistClient, email, "Pharmacist@123");
        pharmacistClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var usersResponse = await pharmacistClient.GetAsync("/api/users?page=1&pageSize=10");
        usersResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var auditResponse = await pharmacistClient.GetAsync("/api/auditlogs?page=1&pageSize=10");
        auditResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private sealed class PagedUsersResponse
    {
        public List<UserListItemDto> Items { get; set; } = [];
    }

    private sealed class PagedAuditLogsResponse
    {
        public List<AuditLogDto> Items { get; set; } = [];
    }
}
