using System.Globalization;
using System.Text;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Audit;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Services;

public interface IAuditLogApiService
{
    Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken = default);

    Task<AuditLogDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class AuditLogApiService : IAuditLogApiService
{
    private readonly PharmacyApiHttpClient _api;

    public AuditLogApiService(PharmacyApiHttpClient api) => _api = api;

    public Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQuery query, CancellationToken cancellationToken = default) =>
        _api.GetAsync<PagedResult<AuditLogDto>>("api/auditlogs?" + BuildQuery(query), cancellationToken);

    public Task<AuditLogDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _api.GetAsync<AuditLogDto>($"api/auditlogs/{id}", cancellationToken);

    internal static string BuildQuery(AuditLogQuery query)
    {
        var builder = new StringBuilder(PharmacyApiHttpClient.BuildPaginationQuery(
            query.Page, query.PageSize, query.Search, query.IsActive));

        if (query.Action.HasValue)
        {
            builder.Append("&action=").Append(query.Action.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.EntityName))
        {
            builder.Append("&entityName=").Append(Uri.EscapeDataString(query.EntityName.Trim()));
        }

        if (query.UserId.HasValue)
        {
            builder.Append("&userId=").Append(query.UserId.Value);
        }

        AppendDateTime(builder, "fromDate", query.FromDate);
        AppendDateTime(builder, "toDate", query.ToDate);

        return builder.ToString();
    }

    private static void AppendDateTime(StringBuilder builder, string name, DateTime? value)
    {
        if (!value.HasValue)
        {
            return;
        }

        builder.Append('&').Append(name).Append('=')
            .Append(Uri.EscapeDataString(value.Value.ToString("O", CultureInfo.InvariantCulture)));
    }
}
