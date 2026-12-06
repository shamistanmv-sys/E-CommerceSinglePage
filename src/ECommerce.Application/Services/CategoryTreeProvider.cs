using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Models.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ECommerce.Application.Services;

internal sealed class CategoryTreeProvider(IApplicationDbContext db, IMemoryCache cache) : ICategoryTreeProvider
{
    private const string CacheKey = "catalog:category-tree";
    private const string CountsCacheKey = "catalog:active-product-counts";

    /// <summary>
    /// Upper bound of staleness for counts (other app instances, missed invalidations).
    /// Short enough to be invisible to visitors, long enough that the GROUP BY runs rarely.
    /// </summary>
    private static readonly TimeSpan CountsTtl = TimeSpan.FromMinutes(2);

    public async Task<CategoryTreeSnapshot> GetAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out CategoryTreeSnapshot? cached) && cached is not null)
            return cached;

        // All languages are cached together; services pick the request's language when mapping.
        var categories = await db.Categories.AsNoTracking().ToListAsync(cancellationToken);
        var nodes = categories.Select(c => new CategoryNode(
            c.Id, c.ParentId, c.Name, c.Slug, c.Description, c.ImageKey, c.SortOrder, c.IsActive,
            c.Translations.Select(t => new CategoryNodeTranslation(t.Language, t.Name, t.Description)).ToList()));

        var snapshot = new CategoryTreeSnapshot(nodes);
        cache.Set(CacheKey, snapshot, TimeSpan.FromMinutes(10));
        return snapshot;
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetActiveProductCountsAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CountsCacheKey, out IReadOnlyDictionary<Guid, int>? cached) && cached is not null)
            return cached;

        var counts = await db.Products
            .Where(p => p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        cache.Set(CountsCacheKey, (IReadOnlyDictionary<Guid, int>)counts, CountsTtl);
        return counts;
    }

    public void Invalidate()
    {
        cache.Remove(CacheKey);
        cache.Remove(CountsCacheKey);
    }

    public void InvalidateProductCounts() => cache.Remove(CountsCacheKey);
}
