using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.IntegrationTests.Infrastructure;

namespace PharmacyManagementSystem.IntegrationTests;

[Collection("Integration")]
public sealed class BackupIntegrationTests
{
    private readonly PharmacyWebApplicationFactory _factory;
    private readonly HttpClient _superAdminClient;

    public BackupIntegrationTests(PharmacyWebApplicationFactory factory)
    {
        _factory = factory;
        _superAdminClient = factory.AuthenticatedClient;
    }

    [Fact]
    public async Task CreateBackup_AuthorizedSuperAdmin_SucceedsAndRecordsMetadata()
    {
        var response = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var backup = await response.Content.ReadFromJsonAsync<DatabaseBackupDto>();
        backup.Should().NotBeNull();
        backup!.FileName.Should().StartWith("PharmacyManagementDb_");
        backup.FileSizeBytes.Should().BeGreaterThan(0);
        backup.Status.Should().Be(DatabaseBackupStatus.Verified);
        backup.CreatedByEmail.Should().NotBeNullOrWhiteSpace();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stored = await db.Set<DatabaseBackup>().FirstAsync(item => item.Id == backup.Id);
        stored.FilePath.Should().NotBeNullOrWhiteSpace();
        File.Exists(stored.FilePath).Should().BeTrue();
    }

    [Fact]
    public async Task CreateBackup_UnauthorizedCashier_ReturnsForbidden()
    {
        var cashierClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _superAdminClient, Roles.Cashier);

        var response = await cashierClient.PostAsJsonAsync("/api/database-backups", new { });
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RestoreBackup_AuthorizedSuperAdmin_CreatesSafetyBackupFile()
    {
        var createResponse = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        createResponse.EnsureSuccessStatusCode();
        var backup = (await createResponse.Content.ReadFromJsonAsync<DatabaseBackupDto>())!;

        var restoreResponse = await _superAdminClient.PostAsJsonAsync(
            $"/api/database-backups/{backup.Id}/restore",
            new RestoreDatabaseBackupRequest { BackupId = backup.Id, ConfirmRestore = true });
        restoreResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        Directory.GetFiles(_factory.BackupStoragePath, "*_PreRestore.bak", SearchOption.TopDirectoryOnly)
            .Should()
            .NotBeEmpty("a pre-restore safety backup file should exist on disk");
    }

    [Fact]
    public async Task RestoreBackup_UnauthorizedAdminWhenDisabled_ReturnsUnauthorized()
    {
        var createResponse = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        createResponse.EnsureSuccessStatusCode();
        var backup = (await createResponse.Content.ReadFromJsonAsync<DatabaseBackupDto>())!;

        var adminClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _superAdminClient, Roles.Admin);

        var response = await adminClient.PostAsJsonAsync(
            $"/api/database-backups/{backup.Id}/restore",
            new RestoreDatabaseBackupRequest { BackupId = backup.Id, ConfirmRestore = true });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task VerifyBackup_InvalidBackupFile_ReturnsBadRequest()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var invalidPath = Path.Combine(_factory.BackupStoragePath, BackupPathSecurityTestHelper.CreateFileName());
        await File.WriteAllTextAsync(invalidPath, "not-a-backup");

        var invalidBackup = new DatabaseBackup
        {
            FileName = Path.GetFileName(invalidPath),
            FilePath = invalidPath,
            Status = DatabaseBackupStatus.Completed,
            BackupType = DatabaseBackupType.Manual,
            CreatedAt = DateTime.UtcNow
        };
        db.Set<DatabaseBackup>().Add(invalidBackup);
        await db.SaveChangesAsync();

        var response = await _superAdminClient.PostAsJsonAsync($"/api/database-backups/{invalidBackup.Id}/verify", new { });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RestoreBackup_MissingBackup_ReturnsNotFound()
    {
        var response = await _superAdminClient.PostAsJsonAsync(
            $"/api/database-backups/{Guid.NewGuid()}/restore",
            new RestoreDatabaseBackupRequest { BackupId = Guid.NewGuid(), ConfirmRestore = true });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RestoreBackup_PathTraversalBackupRecord_IsRejected()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var traversalBackup = new DatabaseBackup
        {
            FileName = "PharmacyManagementDb_20260101_120000.bak",
            FilePath = Path.Combine(_factory.BackupStoragePath, "..", "outside.bak"),
            Status = DatabaseBackupStatus.Verified,
            BackupType = DatabaseBackupType.Manual,
            CreatedAt = DateTime.UtcNow
        };
        db.Set<DatabaseBackup>().Add(traversalBackup);
        await db.SaveChangesAsync();

        var response = await _superAdminClient.PostAsJsonAsync(
            $"/api/database-backups/{traversalBackup.Id}/restore",
            new RestoreDatabaseBackupRequest { BackupId = traversalBackup.Id, ConfirmRestore = true });

        response.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateBackup_WritesAuditLog()
    {
        var createResponse = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        createResponse.EnsureSuccessStatusCode();
        var backup = (await createResponse.Content.ReadFromJsonAsync<DatabaseBackupDto>())!;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var audit = await db.AuditLogs
            .Where(log => log.Action == AuditAction.DatabaseBackupCreated && log.EntityId == backup.Id)
            .FirstOrDefaultAsync();
        audit.Should().NotBeNull();
    }

    [Fact]
    public async Task GetBackupHistory_RecordsMetadata()
    {
        var createResponse = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        createResponse.EnsureSuccessStatusCode();

        var listResponse = await _superAdminClient.GetAsync("/api/database-backups?page=1&pageSize=10");
        listResponse.EnsureSuccessStatusCode();
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<DatabaseBackupDto>>();
        page!.Items.Should().NotBeEmpty();
        page.Items[0].FileName.Should().Contain("PharmacyManagementDb_");
    }

    [Fact]
    public async Task RestoreBackup_DatabaseRemainsAccessibleAfterRestore()
    {
        var createResponse = await _superAdminClient.PostAsJsonAsync("/api/database-backups", new { });
        createResponse.EnsureSuccessStatusCode();
        var backup = (await createResponse.Content.ReadFromJsonAsync<DatabaseBackupDto>())!;

        var restoreResponse = await _superAdminClient.PostAsJsonAsync(
            $"/api/database-backups/{backup.Id}/restore",
            new RestoreDatabaseBackupRequest { BackupId = backup.Id, ConfirmRestore = true });
        restoreResponse.EnsureSuccessStatusCode();

        var medicinesResponse = await _superAdminClient.GetAsync("/api/medicines?page=1&pageSize=1");
        medicinesResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BackupEndpoints_Pharmacist_ReturnsForbidden()
    {
        var pharmacistClient = await SecurityTestHelper.CreateAuthenticatedClientAsync(
            _factory, _superAdminClient, Roles.Pharmacist);

        var response = await pharmacistClient.GetAsync("/api/database-backups?page=1&pageSize=10");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RestoreBackup_WithoutConfirmation_ReturnsBadRequest()
    {
        var response = await _superAdminClient.PostAsJsonAsync(
            $"/api/database-backups/{Guid.NewGuid()}/restore",
            new RestoreDatabaseBackupRequest { BackupId = Guid.NewGuid(), ConfirmRestore = false });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

internal static class BackupPathSecurityTestHelper
{
    public static string CreateFileName() =>
        $"PharmacyManagementDb_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bak";
}
