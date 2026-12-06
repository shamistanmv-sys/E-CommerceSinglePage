namespace ECommerce.Application.Dtos.Categories;

/// <param name="Name">Name in the default language.</param>
/// <param name="Translations">Texts in other languages. <c>null</c> keeps the existing translations; a list replaces them.</param>
public sealed record UpsertCategoryRequest(
    string Name,
    string? Slug,
    string? Description,
    Guid? ParentId,
    int? SortOrder,
    bool IsActive = true,
    IReadOnlyList<CategoryTranslationDto>? Translations = null);
