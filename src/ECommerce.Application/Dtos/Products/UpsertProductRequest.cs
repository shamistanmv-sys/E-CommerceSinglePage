namespace ECommerce.Application.Dtos.Products;

/// <param name="Name">Name in the default language.</param>
/// <param name="Translations">Texts in other languages. <c>null</c> keeps the existing translations; a list replaces them.</param>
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
    bool IsFeatured = false,
    IReadOnlyList<ProductTranslationDto>? Translations = null);
