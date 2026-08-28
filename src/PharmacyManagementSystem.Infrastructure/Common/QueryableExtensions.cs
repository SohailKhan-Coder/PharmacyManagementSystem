using Microsoft.EntityFrameworkCore;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Domain.Common;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class QueryableExtensions
{
    public static IQueryable<T> ApplyActiveFilter<T>(this IQueryable<T> query, bool? isActive)
        where T : AuditableEntity
    {
        if (isActive.HasValue)
        {
            query = query.Where(entity => entity.IsActive == isActive.Value);
        }

        return query;
    }

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        var page = pagination.Page < 1 ? 1 : pagination.Page;
        var pageSize = pagination.PageSize is < 1 or > 100 ? 10 : pagination.PageSize;

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
