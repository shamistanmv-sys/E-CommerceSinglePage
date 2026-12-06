using ECommerce.Application.Models.Catalog;

namespace ECommerce.Application.Interfaces;

/// <summary>Cached, in-memory category tree shared by the catalog services.</summary>
public interface ICategoryTreeProvider
{
    Task<CategoryTreeSnapshot> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Must be called after any category change.</summary>
    void Invalidate();
}
