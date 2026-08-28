using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IDatabaseBackupApiService
{
    Task<BackupSettingsResponse> GetPermissionsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<DatabaseBackupDto>> GetHistoryAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> CreateAsync(CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> VerifyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> RestoreAsync(Guid id, RestoreDatabaseBackupRequest request, CancellationToken cancellationToken = default);
}

public sealed class DatabaseBackupApiService : IDatabaseBackupApiService
{
    private readonly PharmacyApiHttpClient _api;

    public DatabaseBackupApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<BackupSettingsResponse> GetPermissionsAsync(CancellationToken cancellationToken = default) =>
        _api.GetAsync<BackupSettingsResponse>("api/database-backups/permissions", cancellationToken);

    public Task<PagedResult<DatabaseBackupDto>> GetHistoryAsync(PaginationQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PagedResult<DatabaseBackupDto>>(
            "api/database-backups?" + PharmacyApiHttpClient.BuildPaginationQuery(query.Page, query.PageSize, query.Search, query.IsActive),
            cancellationToken);

    public Task<DatabaseBackupDto> CreateAsync(CancellationToken cancellationToken = default) =>
        _api.PostAsync<DatabaseBackupDto>("api/database-backups", new { }, cancellationToken);

    public Task<DatabaseBackupDto> VerifyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.PostAsync<DatabaseBackupDto>($"api/database-backups/{id}/verify", new { }, cancellationToken);

    public Task<DatabaseBackupDto> RestoreAsync(
        Guid id,
        RestoreDatabaseBackupRequest request,
        CancellationToken cancellationToken = default) =>
        _api.PostAsync<DatabaseBackupDto>($"api/database-backups/{id}/restore", request, cancellationToken);
}
