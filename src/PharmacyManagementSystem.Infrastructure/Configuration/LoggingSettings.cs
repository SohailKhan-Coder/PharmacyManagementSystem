namespace PharmacyManagementSystem.Infrastructure.Configuration;

public sealed class LoggingSettings
{
    public const string SectionName = "ApplicationLogging";

    /// <summary>
    /// Optional file path for rolling log files. Must not be under wwwroot.
    /// When empty, logs are written to the console only.
    /// </summary>
    public string? FilePath { get; set; }

    public int RetainedFileCountLimit { get; set; } = 31;

    public long FileSizeLimitBytes { get; set; } = 10_485_760;

    public int SlowRequestThresholdMs { get; set; } = 1000;

    public bool EnableRequestLogging { get; set; } = true;
}
