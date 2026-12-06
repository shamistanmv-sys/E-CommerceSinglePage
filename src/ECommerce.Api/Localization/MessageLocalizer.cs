using System.Globalization;
using System.Text.RegularExpressions;
using ECommerce.Api.Resources;
using Microsoft.Extensions.Localization;

namespace ECommerce.Api.Localization;

internal sealed partial class MessageLocalizer(IStringLocalizer<SharedResource> localizer) : IMessageLocalizer
{
    public string this[string key] => Get(key);

    public string Get(string key, IReadOnlyDictionary<string, object?>? arguments = null, string? fallback = null)
    {
        var entry = localizer[key];
        var template = entry.ResourceNotFound ? fallback ?? key : entry.Value;

        if (arguments is null || arguments.Count == 0)
            return template;

        return PlaceholderRegex().Replace(template, match =>
            arguments.TryGetValue(match.Groups[1].Value, out var value)
                ? Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty
                : match.Value);
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex PlaceholderRegex();
}
