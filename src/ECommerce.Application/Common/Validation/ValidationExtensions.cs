using FluentValidation;

namespace ECommerce.Application.Common.Validation;

public static class ValidationExtensions
{
    /// <summary>Validates the request and throws <see cref="ValidationException"/> with all errors when invalid.</summary>
    public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }

    /// <summary>
    /// Validator rules carry a translation key as their error code (e.g. <c>Product.NameRequired</c>);
    /// the API layer translates it. Placeholders such as <c>{MaxLength}</c> are filled by FluentValidation.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> ValidSlug<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule
            .MaximumLength(maxLength).WithErrorCode("Validation.SlugMaxLength")
            .Must(slug => slug is null || SlugGenerator.IsValid(slug)).WithErrorCode("Validation.SlugFormat");
}
