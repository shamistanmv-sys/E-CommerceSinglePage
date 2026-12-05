using System.Globalization;
using System.Text;

namespace ECommerce.Application.Common;

/// <summary>
/// Creates URL-friendly, ASCII-only slugs. Azerbaijani-specific letters are transliterated
/// explicitly; other accented Latin letters are stripped of diacritics.
/// </summary>
public static class SlugGenerator
{
    private static readonly Dictionary<char, string> Transliterations = new()
    {
        ['ə'] = "e", ['Ə'] = "e",
        ['ı'] = "i", ['I'] = "i", ['İ'] = "i",
        ['ö'] = "o", ['Ö'] = "o",
        ['ü'] = "u", ['Ü'] = "u",
        ['ş'] = "s", ['Ş'] = "s",
        ['ç'] = "c", ['Ç'] = "c",
        ['ğ'] = "g", ['Ğ'] = "g",
    };

    public static string Generate(string value, int maxLength = 180)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        var previousWasDash = true; // avoids a leading dash

        foreach (var ch in value.Trim())
        {
            if (Transliterations.TryGetValue(ch, out var replacement))
            {
                builder.Append(replacement);
                previousWasDash = false;
                continue;
            }

            var normalized = ch.ToString().Normalize(NormalizationForm.FormD);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;

                if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
                {
                    builder.Append(c);
                    previousWasDash = false;
                }
                else if (c is >= 'A' and <= 'Z')
                {
                    builder.Append(char.ToLowerInvariant(c));
                    previousWasDash = false;
                }
                else if (!previousWasDash)
                {
                    builder.Append('-');
                    previousWasDash = true;
                }
            }
        }

        var slug = builder.ToString().TrimEnd('-');
        if (slug.Length > maxLength)
            slug = slug[..maxLength].TrimEnd('-');

        return slug;
    }

    public static bool IsValid(string slug) =>
        !string.IsNullOrEmpty(slug)
        && slug.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-')
        && !slug.StartsWith('-')
        && !slug.EndsWith('-')
        && !slug.Contains("--", StringComparison.Ordinal);
}
