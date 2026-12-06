using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Common.Models;

public static class PagingExtensions
{
    /// <summary>
    /// Loads one page and the total count. The page is read first: when it is not full (the last or only page),
    /// the total is known without a COUNT(*) — on big tables COUNT is the most expensive part of a list request.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int? page, int? pageSize, CancellationToken cancellationToken)
    {
        var (p, size) = PagingDefaults.Normalize(page, pageSize);
        var skip = (p - 1) * size;
        var items = await query.Skip(skip).Take(size).ToListAsync(cancellationToken);

        var total = items.Count < size && (items.Count > 0 || p == 1)
            ? skip + items.Count
            : await query.CountAsync(cancellationToken);

        return new PagedResult<T>(items, p, size, total);
    }
}
