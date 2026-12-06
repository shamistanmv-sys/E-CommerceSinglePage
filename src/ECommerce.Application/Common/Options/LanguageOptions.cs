namespace ECommerce.Application.Common.Options;

/// <summary>
/// Languages of the shop (configuration section "Localization").
/// The default language is stored in the main columns (Name, Description...); every other
/// supported language is stored as a translation row and falls back to the default when missing.
/// </summary>
public sealed class LanguageOptions
{
    public const string SectionName = "Localization";

    public string DefaultLanguage { get; set; } = "az";

    public string[] SupportedLanguages { get; set; } = ["az"];

    /// <summary>Supported languages except the default one — the languages that can have translations.</summary>
    public IEnumerable<string> TranslationLanguages =>
        SupportedLanguages.Where(l => !l.Equals(DefaultLanguage, StringComparison.OrdinalIgnoreCase));
}
