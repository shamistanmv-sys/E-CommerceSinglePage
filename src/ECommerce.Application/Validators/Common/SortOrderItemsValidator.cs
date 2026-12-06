using ECommerce.Application.Dtos.Common;
using FluentValidation;

namespace ECommerce.Application.Validators.Common;

public sealed class SortOrderItemsValidator : AbstractValidator<IReadOnlyList<SortOrderItem>>
{
    public SortOrderItemsValidator()
    {
        RuleFor(x => x).NotEmpty().WithErrorCode("Validation.ListEmpty");
        RuleFor(x => x)
            .Must(items => items.Select(i => i.Id).Distinct().Count() == items.Count)
            .WithErrorCode("Validation.ListDuplicates");
        RuleForEach(x => x).ChildRules(item =>
            item.RuleFor(i => i.SortOrder).InclusiveBetween(0, 100_000).WithErrorCode("Validation.SortOrderRange"));
    }
}
