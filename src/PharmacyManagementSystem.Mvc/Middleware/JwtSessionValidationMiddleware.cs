using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Middleware;

public sealed class JwtSessionValidationMiddleware
{
    private readonly RequestDelegate _next;

    public JwtSessionValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITokenStorageService tokenStorage,
        IAuthSessionService authSessionService)
    {
        if (context.User.Identity?.IsAuthenticated == true && tokenStorage.IsExpired())
        {
            await authSessionService.SignOutAsync();
            context.Response.Redirect("/Account/Login?expired=true");
            return;
        }

        await _next(context);
    }
}
