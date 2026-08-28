namespace PharmacyManagementSystem.Application.Common.Models.Backup;

public sealed class RestoreDatabaseBackupRequest
{
    public Guid BackupId { get; set; }

    public bool ConfirmRestore { get; set; }
}
