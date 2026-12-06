using ECommerce.Application.Dtos.Categories;

namespace ECommerce.Application.Dtos.Products;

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
    IReadOnlyList<BreadcrumbDto> Breadcrumbs,
    int ViewCount);
