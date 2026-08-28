using Microsoft.AspNetCore.Builder;
using PharmacyManagementSystem.Infrastructure.Middleware;

namespace PharmacyManagementSystem.Infrastructure;

public static class MiddlewareExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
        app.UseMiddleware<RequestLoggingMiddleware>();
}
