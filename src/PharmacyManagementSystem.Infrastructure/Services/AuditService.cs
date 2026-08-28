using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Domain.Entities;
using PharmacyManagementSystem.Domain.Enums;
using PharmacyManagementSystem.Infrastructure.Common;
using PharmacyManagementSystem.Infrastructure.Data;

namespace PharmacyManagementSystem.Infrastructure.Services;

public sealed class AuditService : IAuditService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        IServiceScopeFactory scopeFactory,
        ICurrentUserService currentUserService,
        ILogger<AuditService> logger)
    {
        _scopeFactory = scopeFactory;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task LogAsync(
        AuditAction action,
        string entityName,
        Guid? entityId = null,
        string? details = null,
        Guid? userId = null,
        string? userEmail = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var auditLog = new AuditLog
            {
                UserId = userId ?? _currentUserService.UserId,
                UserEmail = userEmail ?? _currentUserService.Email,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = SanitizeDetails(details),
                IpAddress = _currentUserService.IpAddress,
                UserAgent = Truncate(_currentUserService.UserAgent, 512),
                CreatedAt = DateTime.UtcNow
            };

            context.AuditLogs.Add(auditLog);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit log for action {Action} on {EntityName}.", action, entityName);
        }
    }

    public async Task<PagedResult<AuditLogDto>> GetLogsAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var logsQuery = context.AuditLogs.AsNoTracking().AsQueryable();

        if (query.Action.HasValue)
        {
            logsQuery = logsQuery.Where(log => log.Action == query.Action.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityName))
        {
            logsQuery = logsQuery.Where(log => log.EntityName == query.EntityName.Trim());
        }

        if (query.UserId.HasValue)
        {
            logsQuery = logsQuery.Where(log => log.UserId == query.UserId.Value);
        }

        if (query.FromDate.HasValue)
        {
            logsQuery = logsQuery.Where(log => log.CreatedAt >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            logsQuery = logsQuery.Where(log => log.CreatedAt <= query.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            logsQuery = logsQuery.Where(log =>
                (log.UserEmail != null && log.UserEmail.Contains(search)) ||
                log.EntityName.Contains(search) ||
                (log.Details != null && log.Details.Contains(search)));
        }

        logsQuery = logsQuery.OrderByDescending(log => log.CreatedAt);

        var paged = await logsQuery
            .Select(log => new AuditLogDto
            {
                Id = log.Id,
                UserId = log.UserId,
                UserEmail = log.UserEmail,
                Action = log.Action,
                EntityName = log.EntityName,
                EntityId = log.EntityId,
                Details = log.Details,
                IpAddress = log.IpAddress,
                CreatedAt = log.CreatedAt
            })
            .ToPagedResultAsync(query, cancellationToken);

        return paged;
    }

    public async Task<AuditLogDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var log = await context.AuditLogs.AsNoTracking()
            .Where(entry => entry.Id == id)
            .Select(entry => new AuditLogDto
            {
                Id = entry.Id,
                UserId = entry.UserId,
                UserEmail = entry.UserEmail,
                Action = entry.Action,
                EntityName = entry.EntityName,
                EntityId = entry.EntityId,
                Details = entry.Details,
                IpAddress = entry.IpAddress,
                CreatedAt = entry.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException($"Audit log with ID '{id}' was not found.");

        return log;
    }

    private static string? SanitizeDetails(string? details)
    {
        if (string.IsNullOrWhiteSpace(details))
        {
            return details;
        }

        var sanitized = details;
        foreach (var marker in new[] { "password", "Password", "token", "Token", "secret", "Secret" })
        {
            if (sanitized.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return "[Redacted sensitive data]";
            }
        }

        return Truncate(sanitized, 4000);
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null ? null : value.Length <= maxLength ? value : value[..maxLength];
}
