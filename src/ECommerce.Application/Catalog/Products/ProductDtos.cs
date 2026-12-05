using ECommerce.Application.Catalog.Categories;

namespace ECommerce.Application.Catalog.Products;

public sealed record CategoryRefDto(Guid Id, string Name, string Slug);

public sealed record ProductImageDto(Guid Id, string Url, string? AltText, bool IsMain, int SortOrder);

public sealed record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    decimal Price,
    decimal? DiscountPrice,
    string Currency,
    bool InStock,
    bool IsFeatured,
    string? MainImageUrl,
    CategoryRefDto Category);

public sealed record ProductDetailsDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    string? ShortDescription,
    string? Description,
    decimal Price,
    decimal? DiscountPrice,
    string Currency,
    int StockQuantity,
    bool InStock,
    bool IsFeatured,
    IReadOnlyList<ProductImageDto> Images,
    CategoryRefDto Category,
    IReadOnlyList<BreadcrumbDto> Breadcrumbs);

public sealed record AdminProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    decimal Price,
    decimal? DiscountPrice,
    int StockQuantity,
    bool IsActive,
    bool IsFeatured,
    string? MainImageUrl,
    CategoryRefDto Category,
    DateTimeOffset UpdatedAt);

public sealed record AdminProductDto(
    Guid Id,
    string Name,
    string Slug,
    string Sku,
    Guid CategoryId,
    string? ShortDescription,
    string? Description,
    decimal Price,
    decimal? DiscountPrice,
    int StockQuantity,
    bool IsActive,
    bool IsFeatured,
    IReadOnlyList<ProductImageDto> Images,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpsertProductRequest(
    string Name,
    string? Slug,
    string Sku,
    Guid CategoryId,
    string? ShortDescription,
    string? Description,
    decimal Price,
    decimal? DiscountPrice,
    int StockQuantity,
    bool IsActive = true,
    bool IsFeatured = false);

/// <summary>Sort keys accepted by product listings.</summary>
public static class ProductSort
{
    public const string Newest = "newest";
    public const string PriceAsc = "price_asc";
    public const string PriceDesc = "price_desc";
    public const string NameAsc = "name_asc";
    public const string NameDesc = "name_desc";

    public static readonly IReadOnlyCollection<string> All = [Newest, PriceAsc, PriceDesc, NameAsc, NameDesc];
}

public sealed record ProductQuery
{
    /// <summary>Category slug; products of all active subcategories are included.</summary>
    public string? Category { get; init; }

    /// <summary>Free text search on name and SKU.</summary>
    public string? Q { get; init; }

    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool? InStock { get; init; }
    public bool? OnSale { get; init; }
    public string? Sort { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}

public sealed record AdminProductQuery
{
    public string? Q { get; init; }
    public Guid? CategoryId { get; init; }
    public bool? IsActive { get; init; }
    public bool? IsFeatured { get; init; }
    public bool? LowStock { get; init; }
    public string? Sort { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}
