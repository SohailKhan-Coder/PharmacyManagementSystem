using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Application.Common.Models.Backup;

public sealed class DatabaseBackupDto
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public string? CreatedByEmail { get; set; }

    public DateTime CreatedAt { get; set; }

    public DatabaseBackupStatus Status { get; set; }

    public DatabaseBackupType BackupType { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public string? ErrorMessage { get; set; }
}
