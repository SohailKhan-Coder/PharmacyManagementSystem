namespace PharmacyManagementSystem.Infrastructure.Configuration;

public sealed class BackupSettings
{
    public const string SectionName = "Backup";

    /// <summary>Absolute or relative path for backup files. Must not be under wwwroot.</summary>
    public string StoragePath { get; set; } = string.Empty;

    /// <summary>When true, Admin users may restore backups. SuperAdmin can always restore.</summary>
    public bool AllowAdminRestore { get; set; }
}
