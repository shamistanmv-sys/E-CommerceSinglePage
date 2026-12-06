namespace ECommerce.Domain.Catalog;

/// <summary>
/// Category texts in an additional language. The default-language texts stay on <see cref="Category"/>
/// itself and are used as fallback when a translation is missing.
/// </summary>
public sealed class CategoryTranslation
{
    public const int LanguageMaxLength = 10;

    private CategoryTranslation()
    {
    }

    internal CategoryTranslation(string language, string name, string? description)
    {
        Language = language;
        Update(name, description);
    }

    /// <summary>Language code, e.g. "en".</summary>
    public string Language { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    internal void Update(string name, string? description)
    {
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
