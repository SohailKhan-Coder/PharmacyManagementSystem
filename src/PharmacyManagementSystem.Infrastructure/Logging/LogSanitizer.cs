using System.Text.RegularExpressions;

namespace PharmacyManagementSystem.Infrastructure.Logging;

public static partial class LogSanitizer
{
    private static readonly string[] SensitiveKeys =
    [
        "password",
        "secret",
        "token",
        "authorization",
        "connectionstring",
        "connection string",
        "creditcard",
        "credit card",
        "cardnumber",
        "card number",
        "cvv",
        "apikey",
        "api key"
    ];

    public static string Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var sanitized = ConnectionStringPattern().Replace(value, "[REDACTED_CONNECTION_STRING]");
        sanitized = BearerTokenPattern().Replace(sanitized, "Bearer [REDACTED]");
        sanitized = JwtPattern().Replace(sanitized, "[REDACTED_JWT]");
        return sanitized;
    }

    public static bool ContainsSensitiveKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var normalized = key.Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("_", string.Empty, StringComparison.OrdinalIgnoreCase)
            .ToLowerInvariant();

        return SensitiveKeys.Any(sensitive =>
            normalized.Contains(sensitive.Replace(" ", string.Empty), StringComparison.Ordinal));
    }

    [GeneratedRegex(@"(?i)(Server|Data Source|Initial Catalog|Database)=([^;""']+)", RegexOptions.Compiled)]
    private static partial Regex ConnectionStringPattern();

    [GeneratedRegex(@"(?i)Bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.Compiled)]
    private static partial Regex BearerTokenPattern();

    [GeneratedRegex(@"eyJ[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+", RegexOptions.Compiled)]
    private static partial Regex JwtPattern();
}
