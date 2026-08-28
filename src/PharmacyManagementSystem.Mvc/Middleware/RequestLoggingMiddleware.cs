using System.Diagnostics;
using Microsoft.Extensions.Options;
using PharmacyManagementSystem.Mvc.Configuration;

namespace PharmacyManagementSystem.Mvc.Middleware;

public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly ApplicationLoggingSettings _settings;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger,
        IOptions<ApplicationLoggingSettings> settings)
    {
        _next = next;
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_settings.EnableRequestLogging)
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var correlationId = context.Items.TryGetValue(CorrelationIdConstants.ItemKey, out var value)
                ? value?.ToString()
                : null;

            var userEmail = context.User.Identity?.IsAuthenticated == true
                ? context.User.Identity?.Name
                : "anonymous";

            var role = context.User.Claims
                .FirstOrDefault(claim => claim.Type == System.Security.Claims.ClaimTypes.Role)?.Value ?? "none";

            if (stopwatch.ElapsedMilliseconds >= _settings.SlowRequestThresholdMs)
            {
                _logger.LogWarning(
                    "Slow MVC request {HttpMethod} {RequestPath} responded {StatusCode} in {ElapsedMs}ms (CorrelationId: {CorrelationId}, User: {UserEmail}, Role: {UserRole})",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    correlationId,
                    userEmail,
                    role);
            }
            else
            {
                _logger.LogInformation(
                    "MVC {HttpMethod} {RequestPath} responded {StatusCode} in {ElapsedMs}ms (CorrelationId: {CorrelationId}, User: {UserEmail}, Role: {UserRole})",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    correlationId,
                    userEmail,
                    role);
            }
        }
    }
}
