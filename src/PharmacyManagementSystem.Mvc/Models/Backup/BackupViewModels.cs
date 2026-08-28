using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Backup;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Backup;

public sealed class BackupListViewModel
{
    public PagedResult<DatabaseBackupDto>? Result { get; set; }

    public BackupSettingsResponse Permissions { get; set; } = new();

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }
}

public sealed class BackupRestoreViewModel
{
    public IReadOnlyList<DatabaseBackupDto> VerifiedBackups { get; set; } = [];

    public BackupSettingsResponse Permissions { get; set; } = new();

    public Guid? SelectedBackupId { get; set; }

    public string? ErrorMessage { get; set; }

    public string? SuccessMessage { get; set; }
}

public static class BackupDisplayHelper
{
    public static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.##} KB";
        }

        if (bytes < 1024L * 1024 * 1024)
        {
            return $"{bytes / (1024.0 * 1024):0.##} MB";
        }

        return $"{bytes / (1024.0 * 1024 * 1024):0.##} GB";
    }

    public static string StatusBadge(DatabaseBackupStatus status) => status switch
    {
        DatabaseBackupStatus.Verified => "text-bg-success",
        DatabaseBackupStatus.Completed => "text-bg-primary",
        DatabaseBackupStatus.Pending => "text-bg-secondary",
        DatabaseBackupStatus.Failed => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    public static string StatusLabel(DatabaseBackupStatus status) => status switch
    {
        DatabaseBackupStatus.Verified => "Verified",
        DatabaseBackupStatus.Completed => "Completed",
        DatabaseBackupStatus.Pending => "Pending",
        DatabaseBackupStatus.Failed => "Failed",
        _ => status.ToString()
    };

    public static string TypeLabel(DatabaseBackupType type) => type switch
    {
        DatabaseBackupType.PreRestoreSafety => "Pre-restore safety",
        DatabaseBackupType.Manual => "Manual",
        _ => type.ToString()
    };
}
