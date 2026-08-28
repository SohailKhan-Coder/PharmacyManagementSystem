using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Backup;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Data;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class DatabaseBackupService : IDatabaseBackupService
{
    private static readonly string[] CriticalTables =
    [
        "AspNetUsers",
        "Medicines",
        "Sales",
        "Purchases",
        "AuditLogs"
    ];

    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly BackupSettings _backupSettings;
    private readonly ILogger<DatabaseBackupService> _logger;
    private readonly string _connectionString;

    public DatabaseBackupService(
        ApplicationDbContext context,
        IConfiguration configuration,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        IOptions<BackupSettings> backupSettings,
        ILogger<DatabaseBackupService> logger)
    {
        _context = context;
        _configuration = configuration;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _backupSettings = backupSettings.Value;
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    }

    public BackupSettingsResponse GetBackupPermissions()
    {
        var isSuperAdmin = _currentUserService.Roles.Contains(Roles.SuperAdmin);
        var isAdmin = _currentUserService.Roles.Contains(Roles.Admin);

        return new BackupSettingsResponse
        {
            AllowAdminRestore = _backupSettings.AllowAdminRestore,
            CanRestore = isSuperAdmin || (isAdmin && _backupSettings.AllowAdminRestore),
            CanVerify = isSuperAdmin || isAdmin
        };
    }

    public async Task<PagedResult<DatabaseBackupDto>> GetHistoryAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        EnsureCanManageBackups();

        var page = query.Page <= 0 ? 1 : query.Page;
        var pageSize = query.PageSize <= 0 ? 10 : Math.Min(query.PageSize, 100);

        var backupsQuery = _context.Set<DatabaseBackup>()
            .AsNoTracking()
            .OrderByDescending(backup => backup.CreatedAt);

        var totalCount = await backupsQuery.CountAsync(cancellationToken);
        var items = await backupsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(backup => ToDto(backup))
            .ToListAsync(cancellationToken);

        return new PagedResult<DatabaseBackupDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<DatabaseBackupDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageBackups();
        var backup = await FindBackupAsync(id, cancellationToken);
        return ToDto(backup);
    }

    public async Task<DatabaseBackupDto> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        EnsureCanManageBackups();

        var storageRoot = BackupPathSecurity.ResolveStorageRoot(_backupSettings.StoragePath);
        Directory.CreateDirectory(storageRoot);

        var fileName = BackupPathSecurity.CreateBackupFileName(DatabaseBackupKind.Manual);
        var filePath = BackupPathSecurity.BuildSecureBackupPath(storageRoot, fileName);

        var backup = new DatabaseBackup
        {
            FileName = fileName,
            FilePath = filePath,
            CreatedByUserId = _currentUserService.UserId,
            CreatedByEmail = _currentUserService.Email,
            Status = DatabaseBackupStatus.Pending,
            BackupType = DatabaseBackupType.Manual,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<DatabaseBackup>().Add(backup);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            await _context.Database.CloseConnectionAsync();

            await ExecuteBackupAsync(filePath, cancellationToken);
            await VerifyBackupFileAsync(filePath, cancellationToken);

            backup.Status = DatabaseBackupStatus.Verified;
            backup.VerifiedAt = DateTime.UtcNow;
            backup.FileSizeBytes = new FileInfo(filePath).Length;
            backup.UpdatedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database backup failed for {BackupId}.", backup.Id);
            backup.Status = DatabaseBackupStatus.Failed;
            backup.ErrorMessage = "Backup operation failed.";
            backup.UpdatedAt = DateTime.UtcNow;

            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                }
                catch (Exception deleteEx)
                {
                    _logger.LogWarning(deleteEx, "Failed to delete incomplete backup file {FilePath}.", filePath);
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        if (backup.Status == DatabaseBackupStatus.Failed)
        {
            throw new BadRequestAppException(backup.ErrorMessage ?? "Backup operation failed.");
        }

        await _auditService.LogAsync(
            AuditAction.DatabaseBackupCreated,
            nameof(DatabaseBackup),
            backup.Id,
            $"Created database backup '{backup.FileName}' ({backup.FileSizeBytes} bytes).",
            cancellationToken: cancellationToken);

        BusinessEventLogger.LogBackupOperation(_logger, "Create", backup.Id, backup.Status.ToString());

        return ToDto(backup);
    }

    public async Task<DatabaseBackupDto> VerifyBackupAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanManageBackups();

        var backup = await FindBackupAsync(id, cancellationToken);
        var storageRoot = BackupPathSecurity.ResolveStorageRoot(_backupSettings.StoragePath);
        var filePath = ResolveExistingBackupPath(storageRoot, backup);

        if (!File.Exists(filePath))
        {
            throw new NotFoundAppException("Backup file was not found on disk.");
        }

        try
        {
            await VerifyBackupFileAsync(filePath, cancellationToken);
            backup.Status = DatabaseBackupStatus.Verified;
            backup.VerifiedAt = DateTime.UtcNow;
            backup.FileSizeBytes = new FileInfo(filePath).Length;
            backup.ErrorMessage = null;
            backup.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.DatabaseBackupVerified,
                nameof(DatabaseBackup),
                backup.Id,
                $"Verified database backup '{backup.FileName}'.",
                cancellationToken: cancellationToken);

            return ToDto(backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Backup verification failed for {BackupId}.", backup.Id);
            backup.Status = DatabaseBackupStatus.Failed;
            backup.ErrorMessage = "Backup verification failed.";
            backup.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            throw new BadRequestAppException("Backup verification failed.");
        }
    }

    public async Task<DatabaseBackupDto> RestoreBackupAsync(
        RestoreDatabaseBackupRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureCanRestore();

        if (!request.ConfirmRestore)
        {
            throw new BadRequestAppException("Restore confirmation is required.");
        }

        var backup = await FindBackupAsync(request.BackupId, cancellationToken);
        if (backup.Status is not (DatabaseBackupStatus.Completed or DatabaseBackupStatus.Verified))
        {
            throw new BadRequestAppException("Only completed or verified backups can be restored.");
        }

        var storageRoot = BackupPathSecurity.ResolveStorageRoot(_backupSettings.StoragePath);
        var restoreFilePath = ResolveExistingBackupPath(storageRoot, backup);

        if (!File.Exists(restoreFilePath))
        {
            throw new NotFoundAppException("Backup file was not found on disk.");
        }

        await VerifyBackupFileAsync(restoreFilePath, cancellationToken);

        var safetyBackup = await CreateSafetyBackupInternalAsync(storageRoot, cancellationToken);

        try
        {
            await ExecuteRestoreAsync(restoreFilePath, cancellationToken);
            await ValidateDatabaseAfterRestoreAsync(cancellationToken);

            await _auditService.LogAsync(
                AuditAction.DatabaseRestoreCompleted,
                nameof(DatabaseBackup),
                backup.Id,
                $"Restored database from backup '{backup.FileName}'. Safety backup id: {safetyBackup.Id}.",
                cancellationToken: cancellationToken);

            BusinessEventLogger.LogRestoreOperation(_logger, backup.Id, "Completed");

            return ToDto(backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database restore failed for backup {BackupId}.", backup.Id);
            throw new BadRequestAppException("Database restore failed. Review server logs for details.");
        }
    }

    private async Task<DatabaseBackup> CreateSafetyBackupInternalAsync(
        string storageRoot,
        CancellationToken cancellationToken)
    {
        var fileName = BackupPathSecurity.CreateBackupFileName(DatabaseBackupKind.PreRestoreSafety);
        var filePath = BackupPathSecurity.BuildSecureBackupPath(storageRoot, fileName);

        var safetyBackup = new DatabaseBackup
        {
            FileName = fileName,
            FilePath = filePath,
            CreatedByUserId = _currentUserService.UserId,
            CreatedByEmail = _currentUserService.Email,
            Status = DatabaseBackupStatus.Pending,
            BackupType = DatabaseBackupType.PreRestoreSafety,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<DatabaseBackup>().Add(safetyBackup);
        await _context.SaveChangesAsync(cancellationToken);

        await ExecuteBackupAsync(filePath, cancellationToken);
        await VerifyBackupFileAsync(filePath, cancellationToken);

        safetyBackup.Status = DatabaseBackupStatus.Verified;
        safetyBackup.VerifiedAt = DateTime.UtcNow;
        safetyBackup.FileSizeBytes = new FileInfo(filePath).Length;
        safetyBackup.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            AuditAction.DatabaseBackupCreated,
            nameof(DatabaseBackup),
            safetyBackup.Id,
            $"Created pre-restore safety backup '{safetyBackup.FileName}'.",
            cancellationToken: cancellationToken);

        return safetyBackup;
    }

    private async Task ExecuteBackupAsync(string filePath, CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("Database name is missing from the connection string.");
        }

        builder.InitialCatalog = "master";
        var escapedPath = filePath.Replace("'", "''");
        var sql = $@"
BACKUP DATABASE [{EscapeIdentifier(databaseName)}]
TO DISK = N'{escapedPath}'
WITH INIT, CHECKSUM;";

        await ExecuteNonQueryAsync(builder.ConnectionString, sql, cancellationToken);
    }

    private async Task VerifyBackupFileAsync(string filePath, CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        builder.InitialCatalog = "master";
        var escapedPath = filePath.Replace("'", "''");
        var sql = $"RESTORE VERIFYONLY FROM DISK = N'{escapedPath}';";
        await ExecuteNonQueryAsync(builder.ConnectionString, sql, cancellationToken);
    }

    private async Task ExecuteRestoreAsync(string filePath, CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("Database name is missing from the connection string.");
        }

        builder.InitialCatalog = "master";
        var masterConnectionString = builder.ConnectionString;

        await _context.Database.CloseConnectionAsync();
        SqlConnection.ClearAllPools();

        var escapedPath = filePath.Replace("'", "''");
        var escapedDatabase = EscapeIdentifier(databaseName);
        var sql = $@"
ALTER DATABASE [{escapedDatabase}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [{escapedDatabase}] FROM DISK = N'{escapedPath}' WITH REPLACE;
ALTER DATABASE [{escapedDatabase}] SET MULTI_USER;";

        await ExecuteNonQueryAsync(masterConnectionString, sql, cancellationToken);
    }

    private async Task ValidateDatabaseAfterRestoreAsync(CancellationToken cancellationToken)
    {
        SqlConnection.ClearAllPools();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var tableName in CriticalTables)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT TOP (1) 1 FROM [{EscapeIdentifier(tableName)}];";
            _ = await command.ExecuteScalarAsync(cancellationToken);
        }

        var pendingMigrations = await _context.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
        {
            throw new BadRequestAppException("Restored database schema is not compatible with the current application version.");
        }

        _ = await _context.Medicines.AsNoTracking().Take(1).CountAsync(cancellationToken);
    }

    private static async Task ExecuteNonQueryAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandTimeout = 0;
        command.CommandText = sql;

        using var reader = await command.ExecuteReaderAsync(CommandBehavior.Default, cancellationToken);
        do
        {
            while (await reader.ReadAsync(cancellationToken))
            {
            }
        }
        while (await reader.NextResultAsync(cancellationToken));
    }

    private async Task<DatabaseBackup> FindBackupAsync(Guid id, CancellationToken cancellationToken)
    {
        var backup = await _context.Set<DatabaseBackup>()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return backup ?? throw new NotFoundAppException("Backup not found.");
    }

    private static string ResolveExistingBackupPath(string storageRoot, DatabaseBackup backup)
    {
        BackupPathSecurity.EnsureWithinRoot(storageRoot, backup.FilePath);
        return BackupPathSecurity.BuildSecureBackupPath(storageRoot, backup.FileName);
    }

    private void EnsureCanManageBackups()
    {
        if (!_currentUserService.Roles.Contains(Roles.SuperAdmin) &&
            !_currentUserService.Roles.Contains(Roles.Admin))
        {
            throw new UnauthorizedAppException("Only administrators can manage database backups.");
        }
    }

    private void EnsureCanRestore()
    {
        var permissions = GetBackupPermissions();
        if (!permissions.CanRestore)
        {
            throw new UnauthorizedAppException("You are not authorized to restore database backups.");
        }
    }

    private static string EscapeIdentifier(string identifier) =>
        identifier.Replace("]", "]]");

    private static DatabaseBackupDto ToDto(DatabaseBackup backup) => new()
    {
        Id = backup.Id,
        FileName = backup.FileName,
        FileSizeBytes = backup.FileSizeBytes,
        CreatedByEmail = backup.CreatedByEmail,
        CreatedAt = backup.CreatedAt,
        Status = backup.Status,
        BackupType = backup.BackupType,
        VerifiedAt = backup.VerifiedAt,
        ErrorMessage = backup.ErrorMessage
    };
}
