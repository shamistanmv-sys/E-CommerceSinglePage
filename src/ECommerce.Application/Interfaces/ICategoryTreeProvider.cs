using ECommerce.Application.Models.Catalog;

namespace ECommerce.Application.Interfaces;

/// <summary>Cached, in-memory category tree (and per-category product counts) shared by the catalog services.</summary>
public interface ICategoryTreeProvider
{
    Task<CategoryTreeSnapshot> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Number of active products directly in each category. Cached: the public category tree is requested on
    /// every page, and counting means a scan of the products table.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> GetActiveProductCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>Must be called after any category change.</summary>
    void Invalidate();

    /// <summary>Must be called after a product is created, deleted, activated/deactivated or moved.</summary>
    void InvalidateProductCounts();
}
