using Serilog;
using Serilog.Events;

namespace PharmacyManagementSystem.Api.Logging;

public static class SerilogBootstrap
{
    public static void ConfigureBootstrapLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .CreateBootstrapLogger();
    }

    public static void ConfigureHost(WebApplicationBuilder builder)
    {
        var loggingSettings = builder.Configuration
            .GetSection(Infrastructure.Configuration.LoggingSettings.SectionName)
            .Get<Infrastructure.Configuration.LoggingSettings>()
            ?? new Infrastructure.Configuration.LoggingSettings();

        var loggerConfiguration = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "PharmacyManagementSystem.Api")
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning);

        if (!string.IsNullOrWhiteSpace(loggingSettings.FilePath))
        {
            ValidateLogPath(loggingSettings.FilePath, builder.Environment.ContentRootPath);

            loggerConfiguration = loggerConfiguration.WriteTo.File(
                loggingSettings.FilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: loggingSettings.RetainedFileCountLimit,
                fileSizeLimitBytes: loggingSettings.FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                shared: true);
        }

        Log.Logger = loggerConfiguration.CreateLogger();
        builder.Host.UseSerilog();
    }

    private static void ValidateLogPath(string filePath, string contentRootPath)
    {
        var fullPath = Path.GetFullPath(
            Path.IsPathRooted(filePath)
                ? filePath
                : Path.Combine(contentRootPath, filePath));

        if (fullPath.Contains($"{Path.DirectorySeparatorChar}wwwroot{Path.DirectorySeparatorChar}",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Application log files must not be stored under wwwroot.");
        }

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
