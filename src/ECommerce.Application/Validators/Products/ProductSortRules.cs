using ECommerce.Application.Constants;
using FluentValidation;

namespace ECommerce.Application.Validators.Products;

internal static class ProductSortRules
{
    public const int MaxSearchLength = 100;

    /// <summary>Accepts only <see cref="ProductSort"/> keys; the allowed list is passed as the {AllowedValues} placeholder.</summary>
    public static IRuleBuilderOptions<T, string?> ValidProductSort<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .Must((_, sort, context) =>
            {
                context.MessageFormatter.AppendArgument("AllowedValues", string.Join(", ", ProductSort.All));
                return sort is null || ProductSort.All.Contains(sort);
            })
            .WithErrorCode("Validation.SortInvalid");
}
