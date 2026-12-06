namespace ECommerce.Application.Dtos.Products;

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
    DateTimeOffset UpdatedAt,
    int ViewCount);
