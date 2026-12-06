using ECommerce.Application.Common.Options;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Dtos.Categories;
using ECommerce.Application.Validators.Common;
using ECommerce.Domain.Catalog;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Validators.Categories;

public sealed class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequest>
{
    public UpsertCategoryRequestValidator(IOptions<LanguageOptions> languages)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithErrorCode("Category.NameRequired")
            .MaximumLength(Category.NameMaxLength).WithErrorCode("Validation.NameMaxLength");

        RuleFor(x => x.Slug).ValidSlug(Category.SlugMaxLength).When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Description)
            .MaximumLength(Category.DescriptionMaxLength).WithErrorCode("Validation.DescriptionMaxLength");

        RuleFor(x => x.SortOrder)
            .InclusiveBetween(0, 100_000).When(x => x.SortOrder.HasValue).WithErrorCode("Validation.SortOrderRange");

        RuleFor(x => x.Translations).ValidTranslationLanguages(t => t.Language, languages.Value);
        RuleForEach(x => x.Translations).ChildRules(t =>
        {
            t.RuleFor(i => i.Name)
                .NotEmpty().WithErrorCode("Validation.TranslationNameRequired")
                .MaximumLength(Category.NameMaxLength).WithErrorCode("Validation.NameMaxLength");
            t.RuleFor(i => i.Description)
                .MaximumLength(Category.DescriptionMaxLength).WithErrorCode("Validation.DescriptionMaxLength");
        });
    }
}
