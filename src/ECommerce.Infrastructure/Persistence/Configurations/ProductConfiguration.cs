using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", t =>
        {
            t.HasCheckConstraint("ck_products_price_non_negative", "price >= 0");
            t.HasCheckConstraint("ck_products_stock_non_negative", "stock_quantity >= 0");
            t.HasCheckConstraint("ck_products_discount_valid",
                "discount_price IS NULL OR (discount_price > 0 AND discount_price < price)");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(Product.SlugMaxLength).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(Product.SkuMaxLength).IsRequired();
        builder.Property(p => p.ShortDescription).HasMaxLength(Product.ShortDescriptionMaxLength);
        builder.Property(p => p.Description).HasMaxLength(Product.DescriptionMaxLength);
        builder.Property(p => p.Price).HasPrecision(18, 2);
        builder.Property(p => p.DiscountPrice).HasPrecision(18, 2);

        builder.Ignore(p => p.EffectivePrice);

        // Written only by raw SQL (ProductViewFlushService); EF never sends it in an UPDATE of the product.
        builder.Property(p => p.ViewCount)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => new { p.IsActive, p.IsFeatured });
        builder.HasIndex(p => p.CreatedAt);

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Images)
            .WithOne()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Images).HasField("_images");

        // Texts in additional languages: one row per (product, language).
        builder.OwnsMany(p => p.Translations, t =>
        {
            t.ToTable("product_translations");
            t.WithOwner().HasForeignKey("ProductId");
            t.HasKey("ProductId", nameof(ProductTranslation.Language));
            t.Property(x => x.Language).HasMaxLength(ProductTranslation.LanguageMaxLength);
            t.Property(x => x.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
            t.Property(x => x.ShortDescription).HasMaxLength(Product.ShortDescriptionMaxLength);
            t.Property(x => x.Description).HasMaxLength(Product.DescriptionMaxLength);
        });
        builder.Navigation(p => p.Translations).HasField("_translations");
    }
}
