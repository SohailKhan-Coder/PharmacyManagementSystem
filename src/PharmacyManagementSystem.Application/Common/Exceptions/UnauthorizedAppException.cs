namespace PharmacyManagementSystem.Application.Common.Exceptions;

public sealed class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message = "Unauthorized access.")
        : base(message)
    {
    }
}
