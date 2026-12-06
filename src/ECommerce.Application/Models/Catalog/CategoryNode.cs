namespace ECommerce.Application.Models.Catalog;

/// <summary>Lightweight, immutable copy of a category used by <see cref="CategoryTreeSnapshot"/>.</summary>
/// <param name="Name">Name in the default language.</param>
public sealed record CategoryNode(
    Guid Id,
    Guid? ParentId,
    string Name,
    string Slug,
    string? Description,
    string? ImageKey,
    int SortOrder,
    bool IsActive,
    IReadOnlyList<CategoryNodeTranslation>? Translations = null)
{
    /// <summary>Name in the given language; falls back to the default-language name.</summary>
    public string NameIn(string language) => Find(language)?.Name ?? Name;

    /// <summary>Description in the given language; falls back to the default-language description.</summary>
    public string? DescriptionIn(string language) => Find(language)?.Description ?? Description;

    private CategoryNodeTranslation? Find(string language) =>
        Translations?.FirstOrDefault(t => t.Language.Equals(language, StringComparison.OrdinalIgnoreCase));
}
