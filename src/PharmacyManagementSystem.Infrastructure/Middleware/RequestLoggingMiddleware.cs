using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyManagementSystem.Infrastructure.Configuration;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Middleware;

public sealed class RequestLoggingMiddleware
{
    private static readonly HashSet<string> ExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/health",
        "/health/live",
        "/health/ready"
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly LoggingSettings _settings;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger,
        IOptions<LoggingSettings> settings)
    {
        _next = next;
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_settings.EnableRequestLogging || ShouldExclude(context.Request.Path))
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
            LogRequest(context, stopwatch.ElapsedMilliseconds);
        }
    }

    private void LogRequest(HttpContext context, long elapsedMs)
    {
        var path = context.Request.Path.Value ?? "/";
        var method = context.Request.Method;
        var statusCode = context.Response.StatusCode;
        var correlationId = context.Items.TryGetValue(CorrelationIdConstants.ItemKey, out var value)
            ? value?.ToString()
            : null;

        var userEmail = context.User.Identity?.IsAuthenticated == true
            ? context.User.Identity?.Name
            : "anonymous";

        var role = context.User.Claims
            .FirstOrDefault(claim => claim.Type == System.Security.Claims.ClaimTypes.Role)?.Value ?? "none";

        if (statusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            BusinessEventLogger.LogAuthorizationFailure(_logger, userEmail, role, path, statusCode);
        }
        else if (statusCode == StatusCodes.Status400BadRequest)
        {
            BusinessEventLogger.LogValidationFailure(
                _logger,
                path,
                "Request validation failed.");
        }

        if (elapsedMs >= _settings.SlowRequestThresholdMs)
        {
            _logger.LogWarning(
                "Slow request {HttpMethod} {RequestPath} responded {StatusCode} in {ElapsedMs}ms (CorrelationId: {CorrelationId}, User: {UserEmail}, Role: {UserRole})",
                method,
                path,
                statusCode,
                elapsedMs,
                correlationId,
                userEmail,
                role);
        }
        else
        {
            _logger.LogInformation(
                "HTTP {HttpMethod} {RequestPath} responded {StatusCode} in {ElapsedMs}ms (CorrelationId: {CorrelationId}, User: {UserEmail}, Role: {UserRole})",
                method,
                path,
                statusCode,
                elapsedMs,
                correlationId,
                userEmail,
                role);
        }
    }

    private static bool ShouldExclude(PathString path)
    {
        var value = path.Value ?? string.Empty;
        return ExcludedPaths.Contains(value);
    }
}
