using System.Text.RegularExpressions;
using PharmacyManagementSystem.Application.Common.Exceptions;

namespace PharmacyManagementSystem.Infrastructure.Backup;

internal static partial class BackupPathSecurity
{
    private static readonly Regex SafeFileNamePattern =
        new(@"^PharmacyManagementDb_\d{8}_\d{6}(?:_Safety|_PreRestore)?\.bak$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string ResolveStorageRoot(string configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new BadRequestAppException("Backup storage path is not configured.");
        }

        if (configuredPath.Contains("..", StringComparison.Ordinal))
        {
            throw new BadRequestAppException("Invalid backup storage path.");
        }

        var fullPath = Path.GetFullPath(configuredPath);

        if (ContainsPublicWebRoot(fullPath))
        {
            throw new BadRequestAppException("Backup storage path must not be located under wwwroot.");
        }

        return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    public static string CreateBackupFileName(DatabaseBackupKind kind = DatabaseBackupKind.Manual)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var suffix = kind switch
        {
            DatabaseBackupKind.PreRestoreSafety => "_PreRestore",
            DatabaseBackupKind.Safety => "_Safety",
            _ => string.Empty
        };

        return $"PharmacyManagementDb_{timestamp}{suffix}.bak";
    }

    public static string BuildSecureBackupPath(string storageRoot, string fileName)
    {
        if (!SafeFileNamePattern.IsMatch(fileName))
        {
            throw new BadRequestAppException("Invalid backup file name.");
        }

        var combined = Path.GetFullPath(Path.Combine(storageRoot, fileName));
        EnsureWithinRoot(storageRoot, combined);
        return combined;
    }

    public static void EnsureWithinRoot(string storageRoot, string fullPath)
    {
        var normalizedRoot = Path.GetFullPath(storageRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var normalizedPath = Path.GetFullPath(fullPath);

        if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestAppException("Invalid backup file path.");
        }
    }

    private static bool ContainsPublicWebRoot(string fullPath)
    {
        var segments = fullPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(segment => segment.Equals("wwwroot", StringComparison.OrdinalIgnoreCase));
    }
}

internal enum DatabaseBackupKind
{
    Manual,
    Safety,
    PreRestoreSafety
}
