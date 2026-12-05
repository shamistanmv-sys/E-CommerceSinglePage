using ECommerce.Application.Common.Validation;
using ECommerce.Domain.Catalog;
using FluentValidation;

namespace ECommerce.Application.Catalog.Products;

public sealed class UpsertProductRequestValidator : AbstractValidator<UpsertProductRequest>
{
    public UpsertProductRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Məhsulun adı mütləqdir.")
            .MaximumLength(Product.NameMaxLength).WithMessage($"Ad maksimum {Product.NameMaxLength} simvol ola bilər.");

        RuleFor(x => x.Slug).ValidSlug(Product.SlugMaxLength).When(x => !string.IsNullOrWhiteSpace(x.Slug));

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU (məhsul kodu) mütləqdir.")
            .MaximumLength(Product.SkuMaxLength).WithMessage($"SKU maksimum {Product.SkuMaxLength} simvol ola bilər.")
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("SKU yalnız hərf, rəqəm, nöqtə, tire və alt xətt ola bilər.");

        RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Kateqoriya seçilməlidir.");

        RuleFor(x => x.ShortDescription)
            .MaximumLength(Product.ShortDescriptionMaxLength)
            .WithMessage($"Qısa təsvir maksimum {Product.ShortDescriptionMaxLength} simvol ola bilər.");

        RuleFor(x => x.Description)
            .MaximumLength(Product.DescriptionMaxLength)
            .WithMessage($"Təsvir maksimum {Product.DescriptionMaxLength} simvol ola bilər.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Qiymət 0-dan böyük olmalıdır.")
            .LessThanOrEqualTo(10_000_000).WithMessage("Qiymət çox böyükdür.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Qiymətdə maksimum 2 onluq rəqəm ola bilər.");

        RuleFor(x => x.DiscountPrice)
            .GreaterThan(0).WithMessage("Endirimli qiymət 0-dan böyük olmalıdır.")
            .LessThan(x => x.Price).WithMessage("Endirimli qiymət əsas qiymətdən az olmalıdır.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Qiymətdə maksimum 2 onluq rəqəm ola bilər.")
            .When(x => x.DiscountPrice.HasValue);

        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stok miqdarı mənfi ola bilməz.")
            .LessThanOrEqualTo(10_000_000).WithMessage("Stok miqdarı çox böyükdür.");
    }
}

public sealed class ProductQueryValidator : AbstractValidator<ProductQuery>
{
    public ProductQueryValidator()
    {
        RuleFor(x => x.Sort)
            .Must(s => s is null || ProductSort.All.Contains(s))
            .WithMessage($"Sıralama dəyəri yanlışdır. Mümkün dəyərlər: {string.Join(", ", ProductSort.All)}.");
        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0).When(x => x.MinPrice.HasValue)
            .WithMessage("Minimum qiymət mənfi ola bilməz.");
        RuleFor(x => x.MaxPrice).GreaterThanOrEqualTo(x => x.MinPrice ?? 0).When(x => x.MaxPrice.HasValue)
            .WithMessage("Maksimum qiymət minimum qiymətdən az ola bilməz.");
        RuleFor(x => x.Q).MaximumLength(100).WithMessage("Axtarış mətni maksimum 100 simvol ola bilər.");
    }
}

public sealed class AdminProductQueryValidator : AbstractValidator<AdminProductQuery>
{
    public AdminProductQueryValidator()
    {
        RuleFor(x => x.Sort)
            .Must(s => s is null || ProductSort.All.Contains(s))
            .WithMessage($"Sıralama dəyəri yanlışdır. Mümkün dəyərlər: {string.Join(", ", ProductSort.All)}.");
        RuleFor(x => x.Q).MaximumLength(100).WithMessage("Axtarış mətni maksimum 100 simvol ola bilər.");
    }
}
