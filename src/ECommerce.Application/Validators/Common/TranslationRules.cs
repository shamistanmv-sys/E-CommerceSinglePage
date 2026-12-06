using ECommerce.Application.Common.Options;
using FluentValidation;

namespace ECommerce.Application.Validators.Common;

internal static class TranslationRules
{
    /// <summary>
    /// Every translation must target a supported, non-default language, and each language may appear only once.
    /// The allowed list comes from configuration (passed as the {AllowedValues} placeholder).
    /// </summary>
    public static IRuleBuilderOptions<T, IReadOnlyList<TItem>?> ValidTranslationLanguages<T, TItem>(
        this IRuleBuilder<T, IReadOnlyList<TItem>?> rule, Func<TItem, string> language, LanguageOptions options)
    {
        var allowed = options.TranslationLanguages.ToList();

        return rule
            .Must((_, items, context) =>
            {
                context.MessageFormatter.AppendArgument("AllowedValues", string.Join(", ", allowed));
                return items is null || items.All(i => allowed.Contains(language(i), StringComparer.OrdinalIgnoreCase));
            })
            .WithErrorCode("Validation.TranslationLanguage")
            .Must(items => items is null || items.Select(language).Distinct(StringComparer.OrdinalIgnoreCase).Count() == items.Count)
            .WithErrorCode("Validation.TranslationDuplicate");
    }
}
