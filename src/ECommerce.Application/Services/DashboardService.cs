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

        var products = db.Products.AsNoTracking();

        // All product figures in ONE pass over the table (count(*) FILTER (...)), instead of five scans.
        var stats = await products
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Active = g.Count(p => p.IsActive),
                Featured = g.Count(p => p.IsFeatured),
                OutOfStock = g.Count(p => p.StockQuantity == 0),
                LowStock = g.Count(p => p.StockQuantity > 0 && p.StockQuantity <= lowStockThreshold),
            })
            .FirstOrDefaultAsync(cancellationToken);

        var categoryStats = await db.Categories
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Count(), Active = g.Count(c => c.IsActive) })
            .FirstOrDefaultAsync(cancellationToken);

        // Uses the (is_read, created_at) index.
        var unread = await db.ContactMessages.CountAsync(m => !m.IsRead, cancellationToken);

        var recent = await products
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .Select(p => new
            {
                p.Id, p.Name, p.Sku, Price = p.EffectivePrice, p.IsActive, p.CreatedAt,
                ImageKey = p.Images.Where(i => i.IsMain).Select(i => i.StorageKey).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return new DashboardDto(
            stats?.Total ?? 0, stats?.Active ?? 0, stats?.Featured ?? 0, stats?.OutOfStock ?? 0, stats?.LowStock ?? 0,
            lowStockThreshold,
            categoryStats?.Total ?? 0, categoryStats?.Active ?? 0, unread,
            recent.Select(r => new RecentProductDto(
                r.Id, r.Name, r.Sku, r.Price, r.IsActive,
                r.ImageKey is null ? null : fileStorage.GetPublicUrl(r.ImageKey), r.CreatedAt)).ToList());
    }
}
