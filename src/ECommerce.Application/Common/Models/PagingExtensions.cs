using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Common.Models;

public static class PagingExtensions
{
    /// <summary>Loads one page and the total count (see the overload with a separate count query).</summary>
    public static Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, int? page, int? pageSize, CancellationToken cancellationToken) =>
        query.ToPagedResultAsync(query, page, pageSize, cancellationToken);

    /// <summary>
    /// Loads one page and the total count. The page is read first: when it is not full (the last or only page),
    /// the total is known without a COUNT(*) — on big tables COUNT is the most expensive part of a list request.
    /// <paramref name="countQuery"/> is the same filter without ORDER BY / projection, so the count stays cheap.
    /// With <paramref name="countLimit"/> counting stops after that many rows (count over LIMIT n+1) and the
    /// result is marked <see cref="PagedResult{T}.IsTotalCapped"/>.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T, TCount>(
        this IQueryable<T> query,
        IQueryable<TCount> countQuery,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken,
        int? countLimit = null)
    {
        var (p, size) = PagingDefaults.Normalize(page, pageSize);
        var skip = (p - 1) * size;
        var items = await query.Skip(skip).Take(size).ToListAsync(cancellationToken);

        if (items.Count < size && (items.Count > 0 || p == 1))
            return new PagedResult<T>(items, p, size, skip + items.Count);

        if (countLimit is not { } limit)
            return new PagedResult<T>(items, p, size, await countQuery.CountAsync(cancellationToken));

        var counted = await countQuery.Take(limit + 1).CountAsync(cancellationToken);
        return counted > limit
            ? new PagedResult<T>(items, p, size, limit, IsTotalCapped: true)
            : new PagedResult<T>(items, p, size, counted);
    }
}
