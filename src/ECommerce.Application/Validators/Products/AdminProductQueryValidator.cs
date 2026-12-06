using ECommerce.Application.Dtos.Products;
using FluentValidation;

namespace ECommerce.Application.Validators.Products;

public sealed class AdminProductQueryValidator : AbstractValidator<AdminProductQuery>
{
    public AdminProductQueryValidator()
    {
        RuleFor(x => x.Sort).ValidProductSort();
        RuleFor(x => x.Q)
            .MaximumLength(ProductSortRules.MaxSearchLength).WithErrorCode("Validation.SearchMaxLength");
    }
}
