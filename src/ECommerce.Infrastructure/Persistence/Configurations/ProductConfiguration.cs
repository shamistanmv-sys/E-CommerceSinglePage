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
            // The stored effective price can never drift from the real prices.
            t.HasCheckConstraint("ck_products_effective_price",
                "effective_price = COALESCE(discount_price, price)");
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

        builder.Property(p => p.EffectivePrice).HasPrecision(18, 2);

        // Written only by raw SQL (ProductViewFlushService); EF never sends it in an UPDATE of the product.
        builder.Property(p => p.ViewCount)
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        // ── Indexes: one per real query shape (see docs/DATABASE.md §5) ───────────────────────────
        // Product page / slug & SKU uniqueness checks.
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => p.Sku).IsUnique();

        // Category pages, newest first (the default sort). Leading category_id also serves the FK
        // (category delete check, product counts), so no separate category_id index is needed.
        builder.HasIndex(p => new { p.CategoryId, p.CreatedAt, p.Id }, "ix_products_category_id_created_at")
            .HasDatabaseName("ix_products_category_id_created_at")
            .IsDescending(false, true, true);

        // Whole catalog newest first, admin list, dashboard "recent products".
        builder.HasIndex(p => new { p.CreatedAt, p.Id }, "ix_products_created_at")
            .HasDatabaseName("ix_products_created_at")
            .IsDescending(true, true);

        // Home page "featured" block: tiny partial index, only rows that can appear there.
        builder.HasIndex(p => p.CreatedAt, "ix_products_featured")
            .HasDatabaseName("ix_products_featured")
            .IsDescending(true)
            .HasFilter("is_active AND is_featured");

        // Price sort and min/max price filters.
        builder.HasIndex(p => new { p.EffectivePrice, p.Id }, "ix_products_effective_price")
            .HasDatabaseName("ix_products_effective_price");

        // Substring search on SKU (LIKE '%...%') — trigram GIN instead of a full table scan.
        // The name search index works on lower(name), which EF cannot express: it is created in the
        // migration AddQueryIndexes with raw SQL (ix_products_name_trgm, ix_product_translations_name_trgm).
        builder.HasIndex(p => p.Sku, "ix_products_sku_trgm")
            .HasDatabaseName("ix_products_sku_trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");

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
