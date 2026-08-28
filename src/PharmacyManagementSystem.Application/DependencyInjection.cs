using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PharmacyManagementSystem.Application.Auth.Validators;

namespace PharmacyManagementSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();
        return services;
    }
}
