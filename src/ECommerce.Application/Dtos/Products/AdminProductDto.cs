namespace ECommerce.Application.Dtos.Products;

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
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ProductTranslationDto> Translations);
