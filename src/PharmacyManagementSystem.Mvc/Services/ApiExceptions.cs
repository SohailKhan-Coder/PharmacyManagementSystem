namespace PharmacyManagementSystem.Mvc.Services;

public sealed class ApiUnauthorizedException : Exception
{
    public ApiUnauthorizedException()
        : base("The API rejected the request because the session is unauthorized or expired.")
    {
    }
}

public sealed class ApiUnavailableException : Exception
{
    public ApiUnavailableException()
        : base("The pharmacy service is temporarily unavailable. Please try again shortly.")
    {
    }
}

public sealed class ApiException : Exception
{
    public ApiException(string message, int statusCode, string? correlationId = null)
        : base(message)
    {
        StatusCode = statusCode;
        CorrelationId = correlationId;
    }

    public int StatusCode { get; }

    public string? CorrelationId { get; }
}
