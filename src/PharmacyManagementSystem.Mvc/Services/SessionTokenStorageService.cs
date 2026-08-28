using PharmacyManagementSystem.Mvc.Constants;

namespace PharmacyManagementSystem.Mvc.Services;

public sealed class SessionTokenStorageService : ITokenStorageService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionTokenStorageService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ISession Session => _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("HTTP session is not available.");

    public void SaveToken(string token, DateTime expiresAt)
    {
        Session.SetString(SessionKeys.AccessToken, token);
        Session.SetString(SessionKeys.TokenExpiresAt, expiresAt.ToUniversalTime().ToString("O"));
    }

    public string? GetToken() => Session.GetString(SessionKeys.AccessToken);

    public DateTime? GetExpiresAt()
    {
        var value = Session.GetString(SessionKeys.TokenExpiresAt);
        return DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiresAt)
            ? expiresAt
            : null;
    }

    public bool IsExpired()
    {
        var expiresAt = GetExpiresAt();
        return expiresAt is null || expiresAt <= DateTime.UtcNow.AddMinutes(1);
    }

    public void Clear()
    {
        Session.Remove(SessionKeys.AccessToken);
        Session.Remove(SessionKeys.TokenExpiresAt);
    }
}
