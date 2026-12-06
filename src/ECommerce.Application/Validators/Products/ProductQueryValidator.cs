using ECommerce.Application.Dtos.Products;
using FluentValidation;

namespace ECommerce.Application.Validators.Products;

public sealed class ProductQueryValidator : AbstractValidator<ProductQuery>
{
    public ProductQueryValidator()
    {
        RuleFor(x => x.Sort).ValidProductSort();
        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0).When(x => x.MinPrice.HasValue).WithErrorCode("Product.MinPriceNegative");
        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(x => x.MinPrice ?? 0).When(x => x.MaxPrice.HasValue).WithErrorCode("Product.MaxPriceLessThanMin");
        RuleFor(x => x.Q)
            .MaximumLength(ProductSortRules.MaxSearchLength).WithErrorCode("Validation.SearchMaxLength");
    }
}
