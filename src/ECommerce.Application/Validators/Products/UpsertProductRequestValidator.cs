using ECommerce.Application.Common.Options;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Dtos.Products;
using ECommerce.Application.Validators.Common;
using ECommerce.Domain.Catalog;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ECommerce.Application.Validators.Products;

public sealed class UpsertProductRequestValidator : AbstractValidator<UpsertProductRequest>
{
    private const decimal MaxPrice = 10_000_000;
    private const int MaxStock = 10_000_000;

    public UpsertProductRequestValidator(IOptions<LanguageOptions> languages)
    {
        RuleFor(x => x.Translations).ValidTranslationLanguages(t => t.Language, languages.Value);
        RuleForEach(x => x.Translations).ChildRules(t =>
        {
            t.RuleFor(i => i.Name)
                .NotEmpty().WithErrorCode("Validation.TranslationNameRequired")
                .MaximumLength(Product.NameMaxLength).WithErrorCode("Validation.NameMaxLength");
            t.RuleFor(i => i.ShortDescription)
                .MaximumLength(Product.ShortDescriptionMaxLength).WithErrorCode("Product.ShortDescriptionMaxLength");
            t.RuleFor(i => i.Description)
                .MaximumLength(Product.DescriptionMaxLength).WithErrorCode("Validation.DescriptionMaxLength");
        });

        RuleFor(x => x.Name)
            .NotEmpty().WithErrorCode("Product.NameRequired")
            .MaximumLength(Product.NameMaxLength).WithErrorCode("Validation.NameMaxLength");

        RuleFor(x => x.Slug).ValidSlug(Product.SlugMaxLength).When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Sku)
            .NotEmpty().WithErrorCode("Product.SkuRequired")
            .MaximumLength(Product.SkuMaxLength).WithErrorCode("Product.SkuMaxLength")
            .Matches("^[A-Za-z0-9._-]+$").WithErrorCode("Product.SkuFormat");

        RuleFor(x => x.CategoryId).NotEmpty().WithErrorCode("Product.CategoryRequired");

        RuleFor(x => x.ShortDescription)
            .MaximumLength(Product.ShortDescriptionMaxLength).WithErrorCode("Product.ShortDescriptionMaxLength");

        RuleFor(x => x.Description)
            .MaximumLength(Product.DescriptionMaxLength).WithErrorCode("Validation.DescriptionMaxLength");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithErrorCode("Product.PricePositive")
            .LessThanOrEqualTo(MaxPrice).WithErrorCode("Product.PriceTooLarge")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithErrorCode("Product.PricePrecision");

        RuleFor(x => x.DiscountPrice)
            .GreaterThan(0).WithErrorCode("Product.DiscountPositive")
            .LessThan(x => x.Price).WithErrorCode("Product.DiscountLessThanPrice")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithErrorCode("Product.PricePrecision")
            .When(x => x.DiscountPrice.HasValue);

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithErrorCode("Product.StockNegative")
            .LessThanOrEqualTo(MaxStock).WithErrorCode("Product.StockTooLarge");
    }
}
