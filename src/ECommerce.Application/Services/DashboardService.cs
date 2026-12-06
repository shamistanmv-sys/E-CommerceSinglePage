using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Options;
using ECommerce.Application.Dtos.Dashboard;
using ECommerce.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Services;

internal sealed class DashboardService(
    IApplicationDbContext db,
    IFileStorage fileStorage,
    IOptions<CatalogOptions> catalogOptions) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken)
    {
        var lowStockThreshold = catalogOptions.Value.LowStockThreshold;

        // Sequential queries: a DbContext instance does not support parallel operations.
        var products = db.Products.AsNoTracking();
        var totalProducts = await products.CountAsync(cancellationToken);
        var activeProducts = await products.CountAsync(p => p.IsActive, cancellationToken);
        var featuredProducts = await products.CountAsync(p => p.IsFeatured, cancellationToken);
        var outOfStock = await products.CountAsync(p => p.StockQuantity == 0, cancellationToken);
        var lowStock = await products.CountAsync(p => p.StockQuantity > 0 && p.StockQuantity <= lowStockThreshold, cancellationToken);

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
            totalProducts, activeProducts, featuredProducts, outOfStock, lowStock, lowStockThreshold,
            totalCategories, activeCategories, unread,
            recent.Select(r => new RecentProductDto(
                r.Id, r.Name, r.Sku, r.Price, r.IsActive,
                r.ImageKey is null ? null : fileStorage.GetPublicUrl(r.ImageKey), r.CreatedAt)).ToList());
    }
}
