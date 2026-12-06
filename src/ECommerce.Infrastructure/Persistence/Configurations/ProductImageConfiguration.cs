using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.Infrastructure.Persistence.Configurations;

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("product_images");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.StorageKey).HasMaxLength(ProductImage.StorageKeyMaxLength).IsRequired();
        builder.Property(i => i.AltText).HasMaxLength(ProductImage.AltTextMaxLength);

        builder.HasIndex(i => new { i.ProductId, i.SortOrder });
    }
}
