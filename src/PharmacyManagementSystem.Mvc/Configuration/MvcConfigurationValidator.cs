using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace PharmacyManagementSystem.Mvc.Configuration;

public static class MvcConfigurationValidator
{
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsProduction() && !environment.IsStaging())
        {
            return;
        }

        var errors = new List<string>();
        var apiBaseUrl = configuration[$"{ApiSettings.SectionName}:BaseUrl"];

        if (string.IsNullOrWhiteSpace(apiBaseUrl))
        {
            errors.Add("Api:BaseUrl is missing. Set Api__BaseUrl to the HTTPS API endpoint.");
        }
        else if (!apiBaseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Api:BaseUrl must use HTTPS in staging/production.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "MVC configuration validation failed:\n- " + string.Join("\n- ", errors));
        }
    }
}
