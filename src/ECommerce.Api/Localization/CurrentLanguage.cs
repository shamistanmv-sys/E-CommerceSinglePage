using System.Globalization;
using ECommerce.Application.Common.Options;
using ECommerce.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace ECommerce.Api.Localization;

/// <summary>
/// Reads the request language set by the request-localization middleware (from Accept-Language).
/// Outside a request (seeding, background work) it falls back to the default language.
/// </summary>
internal sealed class CurrentLanguage(IOptions<LanguageOptions> options) : ICurrentLanguage
{
    public string DefaultCode => options.Value.DefaultLanguage;

    public string Code
    {
        get
        {
            var culture = CultureInfo.CurrentUICulture;
            var supported = options.Value.SupportedLanguages;
            return supported.FirstOrDefault(l => l.Equals(culture.Name, StringComparison.OrdinalIgnoreCase))
                   ?? supported.FirstOrDefault(l => l.Equals(culture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase))
                   ?? DefaultCode;
        }
    }
}
