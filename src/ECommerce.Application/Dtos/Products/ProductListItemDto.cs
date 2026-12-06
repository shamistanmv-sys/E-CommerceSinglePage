namespace ECommerce.Application.Dtos.Products;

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
    CategoryRefDto Category,
    int ViewCount);
