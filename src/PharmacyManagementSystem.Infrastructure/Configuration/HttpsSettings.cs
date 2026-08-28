namespace PharmacyManagementSystem.Infrastructure.Configuration;

public sealed class HttpsSettings
{
    public const string SectionName = "Https";

    /// <summary>
    /// Enables HTTPS redirection middleware. Disable when TLS is terminated at a reverse proxy
    /// and the app listens on HTTP internally (e.g. Docker behind nginx/IIS).
    /// </summary>
    public bool RedirectionEnabled { get; set; } = true;
}
