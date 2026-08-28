using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Exceptions;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/_diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;

    public DiagnosticsController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    [HttpGet("unhandled")]
    [AllowAnonymous]
    public IActionResult Unhandled()
    {
        EnsureTestingEnvironment();
        throw new InvalidOperationException("Diagnostic unhandled exception.");
    }

    [HttpGet("not-found")]
    [AllowAnonymous]
    public IActionResult NotFoundSample()
    {
        EnsureTestingEnvironment();
        throw new NotFoundAppException("Diagnostic resource was not found.");
    }

    [HttpGet("conflict")]
    [AllowAnonymous]
    public IActionResult ConflictSample()
    {
        EnsureTestingEnvironment();
        throw new ConflictAppException("Diagnostic conflict occurred.");
    }

    [HttpGet("bad-request")]
    [AllowAnonymous]
    public IActionResult BadRequestSample()
    {
        EnsureTestingEnvironment();
        throw new BadRequestAppException("Diagnostic validation failed.");
    }

    private void EnsureTestingEnvironment()
    {
        if (!_environment.IsEnvironment("Testing"))
        {
            throw new NotFoundAppException("Diagnostics are not available.");
        }
    }
}
