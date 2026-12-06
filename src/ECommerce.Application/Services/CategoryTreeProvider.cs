using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Models.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ECommerce.Application.Services;

internal sealed class CategoryTreeProvider(IApplicationDbContext db, IMemoryCache cache) : ICategoryTreeProvider
{
    private const string CacheKey = "catalog:category-tree";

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

    public void Invalidate() => cache.Remove(CacheKey);
}
