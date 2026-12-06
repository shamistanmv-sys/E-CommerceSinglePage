namespace ECommerce.Application.Dtos.Categories;

public sealed record AdminCategoryDto(
    Guid Id,
    Guid? ParentId,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int SortOrder,
    bool IsActive,
    int ProductCount,
    int ChildCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<CategoryTranslationDto> Translations);
