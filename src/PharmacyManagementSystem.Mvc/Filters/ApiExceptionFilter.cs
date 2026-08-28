using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PharmacyManagementSystem.Mvc.Middleware;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Filters;

public sealed class ApiExceptionFilter : IAsyncExceptionFilter
{
    private readonly IAuthSessionService _authSessionService;
    private readonly ILogger<ApiExceptionFilter> _logger;

    public ApiExceptionFilter(
        IAuthSessionService authSessionService,
        ILogger<ApiExceptionFilter> logger)
    {
        _authSessionService = authSessionService;
        _logger = logger;
    }

    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.Exception is ApiUnauthorizedException)
        {
            await _authSessionService.SignOutAsync();
            context.Result = new RedirectToActionResult("Login", "Account", new { expired = true });
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is ApiUnavailableException unavailableException)
        {
            _logger.LogError(unavailableException, "API unavailable while processing MVC request.");
            context.Result = CreateErrorResult(
                unavailableException.Message,
                StatusCodes.Status503ServiceUnavailable,
                GetCorrelationId(context));
            context.ExceptionHandled = true;
            return;
        }

        if (context.Exception is ApiException apiException)
        {
            _logger.LogWarning(
                apiException,
                "API returned status {StatusCode} for MVC request.",
                apiException.StatusCode);

            context.Result = CreateErrorResult(
                GetUserFriendlyMessage(apiException),
                apiException.StatusCode,
                apiException.CorrelationId ?? GetCorrelationId(context));
            context.ExceptionHandled = true;
        }
    }

    private static ViewResult CreateErrorResult(string message, int statusCode, string? correlationId) =>
        new()
        {
            ViewName = "Error",
            ViewData =
            {
                ["ErrorMessage"] = message,
                ["StatusCode"] = statusCode,
                ["CorrelationId"] = correlationId
            }
        };

    private static string GetUserFriendlyMessage(ApiException apiException) => apiException.StatusCode switch
    {
        StatusCodes.Status400BadRequest => apiException.Message,
        StatusCodes.Status401Unauthorized => "Your session has expired. Please sign in again.",
        StatusCodes.Status403Forbidden => "You do not have permission to perform this action.",
        StatusCodes.Status404NotFound => apiException.Message,
        StatusCodes.Status409Conflict => apiException.Message,
        StatusCodes.Status500InternalServerError =>
            "An unexpected error occurred. Please try again later or contact support.",
        _ => apiException.Message
    };

    private static string? GetCorrelationId(ExceptionContext context) =>
        context.HttpContext.Items.TryGetValue(CorrelationIdConstants.ItemKey, out var value)
            ? value?.ToString()
            : null;
}
