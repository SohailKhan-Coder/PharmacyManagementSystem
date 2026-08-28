namespace PharmacyManagementSystem.Application.Common.Models.Backup;

public sealed class BackupSettingsResponse
{
    public bool AllowAdminRestore { get; set; }

    public bool CanRestore { get; set; }

    public bool CanVerify { get; set; }
}
