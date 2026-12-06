namespace ECommerce.Domain.Catalog;

/// <summary>
/// Product texts in an additional language. The default-language texts stay on <see cref="Product"/>
/// itself and are used as fallback when a translation is missing.
/// </summary>
public sealed class ProductTranslation
{
    public const int LanguageMaxLength = 10;

    private ProductTranslation()
    {
    }

    internal ProductTranslation(string language, string name, string? shortDescription, string? description)
    {
        Language = language;
        Update(name, shortDescription, description);
    }

    /// <summary>Language code, e.g. "en".</summary>
    public string Language { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;
    public string? ShortDescription { get; private set; }
    public string? Description { get; private set; }

    internal void Update(string name, string? shortDescription, string? description)
    {
        Name = name.Trim();
        ShortDescription = string.IsNullOrWhiteSpace(shortDescription) ? null : shortDescription.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
