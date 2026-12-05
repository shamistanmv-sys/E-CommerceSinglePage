using ECommerce.Domain.Catalog;
using ECommerce.Domain.Common;

namespace ECommerce.Tests.Unit;

public sealed class ProductTests
{
    private static Product NewProduct() => new("Drel", "drel", "drl-1", Guid.NewGuid());

    [Fact]
    public void Sku_is_normalized_to_upper_case()
    {
        Assert.Equal("DRL-1", NewProduct().Sku);
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(100, 150)]
    [InlineData(100, 0)]
    [InlineData(100, -5)]
    public void Discount_price_must_be_between_zero_and_price(decimal price, decimal discount)
    {
        Assert.Throws<DomainException>(() => NewProduct().SetPricing(price, discount));
    }

    [Fact]
    public void Effective_price_uses_discount_when_present()
    {
        var product = NewProduct();
        product.SetPricing(100m, 79.99m);
        Assert.Equal(79.99m, product.EffectivePrice);

        product.SetPricing(100m, null);
        Assert.Equal(100m, product.EffectivePrice);
    }

    [Fact]
    public void First_image_becomes_main_and_main_moves_when_removed()
    {
        var product = NewProduct();
        var first = product.AddImage("a.jpg", null);
        var second = product.AddImage("b.jpg", null);

        Assert.True(first.IsMain);
        Assert.False(second.IsMain);

        product.SetMainImage(second.Id);
        Assert.False(first.IsMain);
        Assert.True(second.IsMain);

        product.RemoveImage(second.Id);
        Assert.True(first.IsMain);
    }

    [Fact]
    public void Image_count_is_limited()
    {
        var product = NewProduct();
        for (var i = 0; i < Product.MaxImages; i++)
            product.AddImage($"{i}.jpg", null);

        Assert.Throws<DomainException>(() => product.AddImage("extra.jpg", null));
    }

    [Fact]
    public void Negative_stock_is_rejected()
    {
        Assert.Throws<DomainException>(() => NewProduct().SetStock(-1));
    }
}
