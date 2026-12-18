using MES.Shared.Paging;
using Microsoft.EntityFrameworkCore;

namespace MES.Application.Common;

public static class QueryExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(
        this IQueryable<T> query,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, total, page.SafePage, page.SafePageSize);
    }

    /// <summary>Case-insensitive "contains" that translates on PostgreSQL and SQL Server.</summary>
    public static string LikePattern(string search)
    {
        return "%" + search
            .Trim()
            .ToUpperInvariant()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_") + "%";
    }
}
