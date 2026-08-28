namespace PharmacyManagementSystem.Application.Common.Exceptions;

public sealed class BadRequestAppException : AppException
{
    public BadRequestAppException(string message) : base(message)
    {
    }
}
