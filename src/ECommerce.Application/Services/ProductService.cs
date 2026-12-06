using System.Linq.Expressions;
using ECommerce.Application.Common;
using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Common.Options;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Constants;
using ECommerce.Application.Dtos.Categories;
using ECommerce.Application.Dtos.Products;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Catalog;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Services;

internal sealed class ProductService(
    IApplicationDbContext db,
    ICategoryTreeProvider treeProvider,
    IFileStorage fileStorage,
    IValidator<UpsertProductRequest> upsertValidator,
    IValidator<ProductQuery> queryValidator,
    IValidator<AdminProductQuery> adminQueryValidator,
    IOptions<CatalogOptions> catalogOptions,
    ICurrentLanguage language) : IProductService
{
    private string Currency => catalogOptions.Value.Currency;

    public async Task<PagedResult<ProductListItemDto>> GetPublicListAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.EnsureValidAsync(query, cancellationToken);
        var tree = await treeProvider.GetAsync(cancellationToken);

        IReadOnlyList<Guid> categoryIds;
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var node = tree.FindBySlug(query.Category);
            if (node is null || !tree.IsVisible(node.Id))
            {
                var (emptyPage, emptySize) = PagingDefaults.Normalize(query.Page, query.PageSize);
                return PagedResult<ProductListItemDto>.Empty(emptyPage, emptySize);
            }

            categoryIds = tree.GetSubtreeIds(node.Id, activeOnly: true);
        }
        else
        {
            categoryIds = tree.GetVisibleIds();
        }

        var lang = language.Code;
        var products = db.Products.AsNoTracking()
            .Where(p => p.IsActive && categoryIds.Contains(p.CategoryId));

        products = ApplySearch(products, query.Q);

        if (query.MinPrice.HasValue)
            products = products.Where(p => (p.DiscountPrice ?? p.Price) >= query.MinPrice.Value);
        if (query.MaxPrice.HasValue)
            products = products.Where(p => (p.DiscountPrice ?? p.Price) <= query.MaxPrice.Value);
        if (query.InStock == true)
            products = products.Where(p => p.StockQuantity > 0);
        if (query.OnSale == true)
            products = products.Where(p => p.DiscountPrice != null);

        var page = await ApplySort(products, query.Sort, lang)
            .Select(RowProjection(lang))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        return page.Map(ToListItem);
    }

    public async Task<IReadOnlyList<ProductListItemDto>> GetFeaturedAsync(int take, CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 24);
        var tree = await treeProvider.GetAsync(cancellationToken);
        var visibleIds = tree.GetVisibleIds();

        var rows = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.IsFeatured && visibleIds.Contains(p.CategoryId))
            .OrderByDescending(p => p.CreatedAt)
            .Take(take)
            .Select(RowProjection(language.Code))
            .ToListAsync(cancellationToken);

        return rows.Select(ToListItem).ToList();
    }

    public async Task<ProductDetailsDto> GetPublicBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Images)
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive, cancellationToken);

        var tree = await treeProvider.GetAsync(cancellationToken);
        if (product is null || !tree.IsVisible(product.CategoryId))
            throw NotFound(slug);

        var lang = language.Code;
        var text = product.Translations.FirstOrDefault(t => t.Language == lang);
        var categoryNode = tree.Find(product.CategoryId)!;

        return new ProductDetailsDto(
            product.Id,
            text?.Name ?? product.Name,
            product.Slug,
            product.Sku,
            text?.ShortDescription ?? product.ShortDescription,
            text?.Description ?? product.Description,
            product.Price,
            product.DiscountPrice,
            Currency,
            product.StockQuantity,
            product.StockQuantity > 0,
            product.IsFeatured,
            MapImages(product.Images),
            new CategoryRefDto(categoryNode.Id, categoryNode.NameIn(lang), categoryNode.Slug),
            tree.GetPath(product.CategoryId).Select(n => new BreadcrumbDto(n.NameIn(lang), n.Slug)).ToList(),
            product.ViewCount);
    }

    public async Task<PagedResult<AdminProductListItemDto>> GetAdminListAsync(AdminProductQuery query, CancellationToken cancellationToken)
    {
        await adminQueryValidator.EnsureValidAsync(query, cancellationToken);
        var products = db.Products.AsNoTracking();

        if (query.CategoryId.HasValue)
        {
            var tree = await treeProvider.GetAsync(cancellationToken);
            var ids = tree.GetSubtreeIds(query.CategoryId.Value, activeOnly: false);
            products = products.Where(p => ids.Contains(p.CategoryId));
        }

        products = ApplySearch(products, query.Q);

        if (query.IsActive.HasValue)
            products = products.Where(p => p.IsActive == query.IsActive.Value);
        if (query.IsFeatured.HasValue)
            products = products.Where(p => p.IsFeatured == query.IsFeatured.Value);
        if (query.LowStock == true)
        {
            var threshold = catalogOptions.Value.LowStockThreshold;
            products = products.Where(p => p.StockQuantity <= threshold);
        }

        // The admin manages the default-language data, whatever the UI language is.
        var lang = language.DefaultCode;
        var page = await ApplySort(products, query.Sort, lang)
            .Select(RowProjection(lang))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        return page.Map(r => new AdminProductListItemDto(
            r.Id, r.Name, r.Slug, r.Sku, r.Price, r.DiscountPrice, r.StockQuantity, r.IsActive, r.IsFeatured,
            ImageUrl(r.MainImageKey), new CategoryRefDto(r.CategoryId, r.CategoryName, r.CategorySlug), r.UpdatedAt,
            r.ViewCount));
    }

    public async Task<AdminProductDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
                          .Include(p => p.Images)
                          .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                      ?? throw NotFound(id);

        return ToAdminDto(product);
    }

    public async Task<AdminProductDto> CreateAsync(UpsertProductRequest request, CancellationToken cancellationToken)
    {
        await upsertValidator.EnsureValidAsync(request, cancellationToken);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureSkuIsFreeAsync(request.Sku, excludeId: null, cancellationToken);

        var slug = await ResolveSlugAsync(request, excludeId: null, cancellationToken);

        var product = new Product(request.Name, slug, request.Sku, request.CategoryId);
        Apply(product, request, slug);

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        return ToAdminDto(product);
    }

    public async Task<AdminProductDto> UpdateAsync(Guid id, UpsertProductRequest request, CancellationToken cancellationToken)
    {
        await upsertValidator.EnsureValidAsync(request, cancellationToken);

        var product = await db.Products
                          .Include(p => p.Images)
                          .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                      ?? throw NotFound(id);

        if (product.CategoryId != request.CategoryId)
            await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);
        await EnsureSkuIsFreeAsync(request.Sku, excludeId: id, cancellationToken);

        var slug = string.IsNullOrWhiteSpace(request.Slug) && request.Name.Trim() == product.Name
            ? product.Slug // keep existing URLs stable when nothing relevant changed
            : await ResolveSlugAsync(request, excludeId: id, cancellationToken);

        Apply(product, request, slug);
        await db.SaveChangesAsync(cancellationToken);

        return ToAdminDto(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products
                          .Include(p => p.Images)
                          .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
                      ?? throw NotFound(id);

        var imageKeys = product.Images.Select(i => i.StorageKey).ToList();

        db.Products.Remove(product);
        await db.SaveChangesAsync(cancellationToken);

        // Files are removed only after the database change succeeded.
        foreach (var key in imageKeys)
            await fileStorage.DeleteAsync(key, cancellationToken);
    }

    private static NotFoundException NotFound(object key) => new("NotFound.Product", ("Key", key));

    private static void Apply(Product product, UpsertProductRequest request, string slug)
    {
        product.SetBasicInfo(request.Name, slug, request.Sku, request.ShortDescription, request.Description);
        product.SetPricing(request.Price, request.DiscountPrice);
        product.SetStock(request.StockQuantity);
        product.SetStatus(request.IsActive, request.IsFeatured);
        product.MoveToCategory(request.CategoryId);

        // null keeps the current translations; a list (also empty) replaces them.
        if (request.Translations is not null)
            product.SetTranslations(request.Translations.Select(t => (t.Language, t.Name, t.ShortDescription, t.Description)));
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
            throw new RequestValidationException("categoryId", "Product.CategoryNotFound");
    }

    private async Task EnsureSkuIsFreeAsync(string sku, Guid? excludeId, CancellationToken cancellationToken)
    {
        var normalized = sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Sku == normalized && p.Id != excludeId, cancellationToken))
            throw new RequestValidationException("sku", "Product.SkuTaken");
    }

    private Task<string> ResolveSlugAsync(UpsertProductRequest request, Guid? excludeId, CancellationToken cancellationToken) =>
        SlugService.ResolveAsync(
            request.Slug,
            request.Name,
            Product.SlugMaxLength,
            slug => db.Products.AnyAsync(p => p.Slug == slug && p.Id != excludeId, cancellationToken));

    private static IQueryable<Product> ApplySearch(IQueryable<Product> products, string? q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return products;

        // Every word must match the name (in any language) or the SKU (case-insensitive, provider-neutral translation).
        foreach (var term in q.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(5))
        {
            var lower = term.ToLowerInvariant();
            var upper = term.ToUpperInvariant();
            products = products.Where(p =>
                p.Name.ToLower().Contains(lower)
                || p.Translations.Any(t => t.Name.ToLower().Contains(lower))
                || p.Sku.Contains(upper));
        }

        return products;
    }

    private static IQueryable<Product> ApplySort(IQueryable<Product> products, string? sort, string lang) => sort switch
    {
        ProductSort.PriceAsc => products.OrderBy(p => p.DiscountPrice ?? p.Price).ThenBy(p => p.Id),
        ProductSort.PriceDesc => products.OrderByDescending(p => p.DiscountPrice ?? p.Price).ThenBy(p => p.Id),
        ProductSort.NameAsc => products.OrderBy(LocalizedName(lang)).ThenBy(p => p.Id),
        ProductSort.NameDesc => products.OrderByDescending(LocalizedName(lang)).ThenBy(p => p.Id),
        _ => products.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
    };

    /// <summary>Name in <paramref name="lang"/>, falling back to the default-language name (translated to SQL).</summary>
    private static Expression<Func<Product, string>> LocalizedName(string lang) =>
        p => p.Translations.Where(t => t.Language == lang).Select(t => t.Name).FirstOrDefault() ?? p.Name;

    /// <summary>Flat SQL projection; URLs are built in memory afterwards.</summary>
    private sealed record ProductRow(
        Guid Id,
        string Name,
        string Slug,
        string Sku,
        string? ShortDescription,
        decimal Price,
        decimal? DiscountPrice,
        int StockQuantity,
        bool IsActive,
        bool IsFeatured,
        Guid CategoryId,
        string CategoryName,
        string CategorySlug,
        string? MainImageKey,
        DateTimeOffset UpdatedAt,
        int ViewCount);

    /// <summary>Texts are taken in <paramref name="lang"/> with fallback to the default language.</summary>
    private static Expression<Func<Product, ProductRow>> RowProjection(string lang) => p => new ProductRow(
        p.Id,
        p.Translations.Where(t => t.Language == lang).Select(t => t.Name).FirstOrDefault() ?? p.Name,
        p.Slug,
        p.Sku,
        p.Translations.Where(t => t.Language == lang).Select(t => t.ShortDescription).FirstOrDefault() ?? p.ShortDescription,
        p.Price,
        p.DiscountPrice,
        p.StockQuantity,
        p.IsActive,
        p.IsFeatured,
        p.CategoryId,
        p.Category!.Translations.Where(t => t.Language == lang).Select(t => t.Name).FirstOrDefault() ?? p.Category.Name,
        p.Category.Slug,
        p.Images.Where(i => i.IsMain).Select(i => i.StorageKey).FirstOrDefault(),
        p.UpdatedAt,
        p.ViewCount);

    private ProductListItemDto ToListItem(ProductRow r) => new(
        r.Id, r.Name, r.Slug, r.Sku, r.ShortDescription, r.Price, r.DiscountPrice, Currency,
        r.StockQuantity > 0, r.IsFeatured, ImageUrl(r.MainImageKey),
        new CategoryRefDto(r.CategoryId, r.CategoryName, r.CategorySlug), r.ViewCount);

    private AdminProductDto ToAdminDto(Product p) => new(
        p.Id, p.Name, p.Slug, p.Sku, p.CategoryId, p.ShortDescription, p.Description, p.Price, p.DiscountPrice,
        p.StockQuantity, p.IsActive, p.IsFeatured, MapImages(p.Images), p.CreatedAt, p.UpdatedAt,
        p.Translations
            .OrderBy(t => t.Language)
            .Select(t => new ProductTranslationDto(t.Language, t.Name, t.ShortDescription, t.Description))
            .ToList());

    private IReadOnlyList<ProductImageDto> MapImages(IEnumerable<ProductImage> images) =>
        images.OrderBy(i => i.SortOrder)
            .Select(i => new ProductImageDto(i.Id, fileStorage.GetPublicUrl(i.StorageKey), i.AltText, i.IsMain, i.SortOrder))
            .ToList();

    private string? ImageUrl(string? key) => key is null ? null : fileStorage.GetPublicUrl(key);
}
