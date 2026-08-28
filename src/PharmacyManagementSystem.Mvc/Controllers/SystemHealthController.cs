using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Mvc.Models.SystemHealth;
using PharmacyManagementSystem.Mvc.Services;

namespace PharmacyManagementSystem.Mvc.Controllers;

[Authorize(Policy = "Administration")]
public sealed class SystemHealthController : Controller
{
    private readonly ISystemHealthApiService _healthService;
    private readonly ILogger<SystemHealthController> _logger;

    public SystemHealthController(
        ISystemHealthApiService healthService,
        ILogger<SystemHealthController> logger)
    {
        _healthService = healthService;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var status = await _healthService.GetStatusAsync(cancellationToken);
            return View(status);
        }
        catch (ApiUnavailableException ex)
        {
            _logger.LogWarning(ex, "System health page could not reach the API.");
            return View(new SystemHealthStatusViewModel
            {
                ApplicationStatus = "Healthy",
                ApiStatus = "Unavailable",
                DatabaseStatus = "Unknown",
                CheckedAtUtc = DateTime.UtcNow
            });
        }
    }
}
