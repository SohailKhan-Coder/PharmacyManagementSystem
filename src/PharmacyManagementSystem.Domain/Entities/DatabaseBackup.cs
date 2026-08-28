using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Domain.Entities;

public class DatabaseBackup : Common.BaseEntity
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>Absolute path on the database server (never exposed to clients).</summary>
    public string FilePath { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public string? CreatedByEmail { get; set; }

    public DatabaseBackupStatus Status { get; set; }

    public DatabaseBackupType BackupType { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public string? ErrorMessage { get; set; }
}
