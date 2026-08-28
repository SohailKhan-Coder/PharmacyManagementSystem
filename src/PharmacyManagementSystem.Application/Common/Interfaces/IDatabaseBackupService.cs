using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IDatabaseBackupService
{
    Task<PagedResult<DatabaseBackupDto>> GetHistoryAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> CreateBackupAsync(CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> VerifyBackupAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DatabaseBackupDto> RestoreBackupAsync(RestoreDatabaseBackupRequest request, CancellationToken cancellationToken = default);

    BackupSettingsResponse GetBackupPermissions();
}
