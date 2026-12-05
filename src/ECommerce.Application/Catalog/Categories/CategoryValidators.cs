using ECommerce.Application.Common.Validation;
using ECommerce.Domain.Catalog;
using FluentValidation;

namespace ECommerce.Application.Catalog.Categories;

public sealed class UpsertCategoryRequestValidator : AbstractValidator<UpsertCategoryRequest>
{
    public UpsertCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kateqoriya adı mütləqdir.")
            .MaximumLength(Category.NameMaxLength).WithMessage($"Ad maksimum {Category.NameMaxLength} simvol ola bilər.");

        RuleFor(x => x.Slug).ValidSlug(Category.SlugMaxLength).When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Description)
            .MaximumLength(Category.DescriptionMaxLength)
            .WithMessage($"Təsvir maksimum {Category.DescriptionMaxLength} simvol ola bilər.");

        RuleFor(x => x.SortOrder)
            .InclusiveBetween(0, 100_000).When(x => x.SortOrder.HasValue)
            .WithMessage("Sıra nömrəsi 0 ilə 100000 arasında olmalıdır.");
    }
}

public sealed class SortOrderItemsValidator : AbstractValidator<IReadOnlyList<SortOrderItem>>
{
    public SortOrderItemsValidator()
    {
        RuleFor(x => x).NotEmpty().WithMessage("Siyahı boş ola bilməz.");
        RuleFor(x => x)
            .Must(items => items.Select(i => i.Id).Distinct().Count() == items.Count)
            .WithMessage("Siyahıda təkrarlanan element var.");
        RuleForEach(x => x).ChildRules(item =>
            item.RuleFor(i => i.SortOrder).InclusiveBetween(0, 100_000).WithMessage("Sıra nömrəsi 0 ilə 100000 arasında olmalıdır."));
    }
}
