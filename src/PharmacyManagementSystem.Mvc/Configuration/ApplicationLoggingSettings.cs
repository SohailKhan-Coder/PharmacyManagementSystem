namespace PharmacyManagementSystem.Mvc.Configuration;

public sealed class ApplicationLoggingSettings
{
    public const string SectionName = "ApplicationLogging";

    public string? FilePath { get; set; }

    public int RetainedFileCountLimit { get; set; } = 31;

    public long FileSizeLimitBytes { get; set; } = 10_485_760;

    public int SlowRequestThresholdMs { get; set; } = 1000;

    public bool EnableRequestLogging { get; set; } = true;
}
