using ECommerce.Application.Models.Catalog;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Common;

namespace ECommerce.Tests.Unit;

public sealed class TranslationTests
{
    private static Product NewProduct() => new("Drel", "drel", "DRL-1", Guid.NewGuid());

    [Fact]
    public void Set_translations_adds_updates_and_removes()
    {
        var product = NewProduct();
        product.SetTranslations([("en", "Drill", "Short", null), ("ru", "Дрель", null, null)]);

        product.SetTranslations([("EN", " Power drill ", null, "Long")]);

        var en = Assert.Single(product.Translations);
        Assert.Equal("en", en.Language);
        Assert.Equal("Power drill", en.Name);
        Assert.Null(en.ShortDescription);
        Assert.Equal("Long", en.Description);
    }

    [Fact]
    public void Duplicate_languages_are_rejected()
    {
        Assert.Throws<DomainException>(() =>
            NewProduct().SetTranslations([("en", "A", null, null), ("EN", "B", null, null)]));
    }

    [Fact]
    public void Translation_name_is_required()
    {
        var category = new Category("Alətlər", "aletler", null, null, 0, true);
        Assert.Throws<DomainException>(() => category.SetTranslations([("en", " ", "Description")]));
    }

    [Fact]
    public void Category_node_falls_back_to_default_language()
    {
        var node = new CategoryNode(Guid.NewGuid(), null, "Alətlər", "aletler", "Təsvir", null, 0, true,
            [new CategoryNodeTranslation("en", "Tools", null)]);

        Assert.Equal("Tools", node.NameIn("en"));
        Assert.Equal("Təsvir", node.DescriptionIn("en"));
        Assert.Equal("Alətlər", node.NameIn("az"));
        Assert.Equal("Alətlər", node.NameIn("ru"));
    }
}
