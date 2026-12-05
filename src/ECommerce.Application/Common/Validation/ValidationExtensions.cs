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

    public static IRuleBuilderOptions<T, string?> ValidSlug<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule
            .MaximumLength(maxLength).WithMessage($"Slug maksimum {maxLength} simvol ola bilər.")
            .Must(slug => slug is null || SlugGenerator.IsValid(slug))
            .WithMessage("Slug yalnız kiçik latın hərfləri, rəqəmlər və tire (-) ola bilər.");
}
