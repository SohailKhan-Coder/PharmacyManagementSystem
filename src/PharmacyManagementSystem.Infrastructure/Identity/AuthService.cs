using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Auth;
using PharmacyManagementSystem.Domain.Constants;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Logging;

namespace PharmacyManagementSystem.Infrastructure.Identity;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenGenerator jwtTokenGenerator,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _jwtTokenGenerator = jwtTokenGenerator;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Role == Roles.SuperAdmin &&
            !_currentUserService.Roles.Contains(Roles.SuperAdmin))
        {
            throw new UnauthorizedAppException("Only SuperAdmin can create users with the SuperAdmin role.");
        }

        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
        {
            throw new ConflictAppException("A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(" ", createResult.Errors.Select(error => error.Description));
            throw new ConflictAppException(errors);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            var errors = string.Join(" ", roleResult.Errors.Select(error => error.Description));
            throw new ConflictAppException(errors);
        }

        await _auditService.LogAsync(
            AuditAction.UserCreated,
            "User",
            user.Id,
            $"Created user {user.Email} with role {request.Role}.",
            cancellationToken: cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user, roles);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapToUserDto(user, roles)
        };
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            BusinessEventLogger.LogLoginFailure(_logger, request.Email, "Unknown email");
            await _auditService.LogAsync(
                AuditAction.LoginFailed,
                "User",
                details: $"Failed login attempt for unknown email '{request.Email}'.",
                userEmail: request.Email,
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            BusinessEventLogger.LogLoginFailure(_logger, request.Email, "Inactive account");
            await _auditService.LogAsync(
                AuditAction.LoginFailed,
                "User",
                user.Id,
                $"Login attempt for inactive account {user.Email}.",
                userEmail: user.Email,
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException("Invalid email or password.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            BusinessEventLogger.LogLoginFailure(_logger, request.Email, "Account locked");
            await _auditService.LogAsync(
                AuditAction.LoginFailed,
                "User",
                user.Id,
                $"Login attempt for locked account {user.Email}.",
                userEmail: user.Email,
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException("Account is locked due to multiple failed login attempts. Try again later.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);

            BusinessEventLogger.LogLoginFailure(_logger, request.Email, "Invalid password");
            await _auditService.LogAsync(
                AuditAction.LoginFailed,
                "User",
                user.Id,
                $"Invalid password for {user.Email}.",
                userEmail: user.Email,
                cancellationToken: cancellationToken);

            throw new UnauthorizedAppException("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        await _auditService.LogAsync(
            AuditAction.Login,
            "User",
            user.Id,
            $"Successful login for {user.Email}.",
            userId: user.Id,
            userEmail: user.Email,
            cancellationToken: cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        BusinessEventLogger.LogLoginSuccess(_logger, user.Email ?? request.Email, roles.FirstOrDefault() ?? "none");
        var (token, expiresAt) = _jwtTokenGenerator.GenerateToken(user, roles);

        return new AuthResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapToUserDto(user, roles)
        };
    }

    public async Task<UserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsAuthenticated || _currentUserService.UserId is null)
        {
            throw new UnauthorizedAppException("User is not authenticated.");
        }

        var user = await _userManager.FindByIdAsync(_currentUserService.UserId.Value.ToString());
        if (user is null || !user.IsActive)
        {
            throw new NotFoundAppException("Current user was not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        return MapToUserDto(user, roles);
    }

    private static UserDto MapToUserDto(ApplicationUser user, IList<string> roles) =>
        new()
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Roles = roles.ToList()
        };
}
