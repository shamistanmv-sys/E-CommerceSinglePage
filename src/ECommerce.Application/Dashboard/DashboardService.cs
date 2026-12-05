using ECommerce.Application.Catalog.Products;
using ECommerce.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Dashboard;

public sealed record DashboardDto(
    int TotalProducts,
    int ActiveProducts,
    int FeaturedProducts,
    int OutOfStockProducts,
    int LowStockProducts,
    int TotalCategories,
    int ActiveCategories,
    int UnreadMessages,
    IReadOnlyList<RecentProductDto> RecentProducts);

public sealed record RecentProductDto(Guid Id, string Name, string Sku, decimal Price, bool IsActive, string? MainImageUrl, DateTimeOffset CreatedAt);

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken);
}

internal sealed class DashboardService(IApplicationDbContext db, IFileStorage fileStorage) : IDashboardService
{
    private const int LowStockThreshold = 5;

    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken)
    {
        // Sequential queries: a DbContext instance does not support parallel operations.
        var products = db.Products.AsNoTracking();
        var totalProducts = await products.CountAsync(cancellationToken);
        var activeProducts = await products.CountAsync(p => p.IsActive, cancellationToken);
        var featuredProducts = await products.CountAsync(p => p.IsFeatured, cancellationToken);
        var outOfStock = await products.CountAsync(p => p.StockQuantity == 0, cancellationToken);
        var lowStock = await products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= LowStockThreshold, cancellationToken);

        var totalCategories = await db.Categories.CountAsync(cancellationToken);
        var activeCategories = await db.Categories.CountAsync(c => c.IsActive, cancellationToken);
        var unread = await db.ContactMessages.CountAsync(m => !m.IsRead, cancellationToken);

        var recent = await products
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .Select(p => new
            {
                p.Id, p.Name, p.Sku, Price = p.DiscountPrice ?? p.Price, p.IsActive, p.CreatedAt,
                ImageKey = p.Images.Where(i => i.IsMain).Select(i => i.StorageKey).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            totalProducts, activeProducts, featuredProducts, outOfStock, lowStock,
            totalCategories, activeCategories, unread,
            recent.Select(r => new RecentProductDto(
                r.Id, r.Name, r.Sku, r.Price, r.IsActive,
                r.ImageKey is null ? null : fileStorage.GetPublicUrl(r.ImageKey), r.CreatedAt)).ToList());
    }
}
