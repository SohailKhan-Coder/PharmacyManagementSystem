using Microsoft.AspNetCore.Diagnostics;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Api.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, message) = exception switch
        {
            UnauthorizedAppException unauthorized => (StatusCodes.Status401Unauthorized, unauthorized.Message),
            NotFoundAppException notFound => (StatusCodes.Status404NotFound, notFound.Message),
            ConflictAppException conflict => (StatusCodes.Status409Conflict, conflict.Message),
            BadRequestAppException badRequest => (StatusCodes.Status400BadRequest, badRequest.Message),
            AppException app => (StatusCodes.Status400BadRequest, app.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {RequestMethod} {RequestPath}.",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Handled application exception on {RequestMethod} {RequestPath}: {ExceptionMessage}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                exception.Message);
        }

        var correlationId = httpContext.Items.TryGetValue(CorrelationIdConstants.ItemKey, out var value)
            ? value?.ToString()
            : null;

        var response = new ApiErrorResponse
        {
            Success = false,
            Message = message,
            CorrelationId = correlationId,
            Detail = _environment.IsDevelopment() && statusCode == StatusCodes.Status500InternalServerError
                ? exception.Message
                : null
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

        return true;
    }
}
