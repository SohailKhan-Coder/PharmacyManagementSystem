using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using PharmacyManagementSystem.Application.Common.Models.Auth;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IAuthSessionService
{
    Task SignInAsync(AuthResponse authResponse);

    Task SignOutAsync();
}

public sealed class AuthSessionService : IAuthSessionService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITokenStorageService _tokenStorage;

    public AuthSessionService(
        IHttpContextAccessor httpContextAccessor,
        ITokenStorageService tokenStorage)
    {
        _httpContextAccessor = httpContextAccessor;
        _tokenStorage = tokenStorage;
    }

    public async Task SignInAsync(AuthResponse authResponse)
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HTTP context is not available.");

        _tokenStorage.SaveToken(authResponse.Token, authResponse.ExpiresAt);

        var claims = BuildClaims(authResponse.User);
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = authResponse.ExpiresAt.ToUniversalTime()
            });
    }

    public async Task SignOutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HTTP context is not available.");

        _tokenStorage.Clear();
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static IEnumerable<Claim> BuildClaims(UserDto user)
    {
        yield return new Claim(ClaimTypes.NameIdentifier, user.Id.ToString());
        yield return new Claim(ClaimTypes.Email, user.Email);
        yield return new Claim(ClaimTypes.Name, user.FullName);

        foreach (var role in user.Roles)
        {
            yield return new Claim(ClaimTypes.Role, role);
        }
    }
}
