namespace PharmacyManagementSystem.Mvc.Services;

public interface ITokenStorageService
{
    void SaveToken(string token, DateTime expiresAt);

    string? GetToken();

    DateTime? GetExpiresAt();

    bool IsExpired();

    void Clear();
}
