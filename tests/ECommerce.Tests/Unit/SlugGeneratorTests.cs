using ECommerce.Application.Common;

namespace ECommerce.Tests.Unit;

public sealed class SlugGeneratorTests
{
    [Theory]
    [InlineData("Xırdavat", "xirdavat")]
    [InlineData("Əl alətləri", "el-aletleri")]
    [InlineData("Elektrik avadanlıqları", "elektrik-avadanliqlari")]
    [InlineData("Açar dəsti 1/4\" və 1/2\", 94 hissəli", "acar-desti-1-4-ve-1-2-94-hisseli")]
    [InlineData("  İş əlcəkləri — ÖLÇÜ: L  ", "is-elcekleri-olcu-l")]
    [InlineData("Şüşə & Güzgü", "suse-guzgu")]
    [InlineData("Café crème", "cafe-creme")]
    public void Generate_transliterates_and_normalizes(string input, string expected) =>
        Assert.Equal(expected, SlugGenerator.Generate(input));

    [Fact]
    public void Generate_respects_max_length_without_trailing_dash()
    {
        var slug = SlugGenerator.Generate("abc def ghi", maxLength: 8);
        Assert.Equal("abc-def", slug);
    }

    [Theory]
    [InlineData("el-aletleri", true)]
    [InlineData("drel-18v", true)]
    [InlineData("El-Aletleri", false)]
    [InlineData("-start", false)]
    [InlineData("end-", false)]
    [InlineData("double--dash", false)]
    [InlineData("əl", false)]
    public void IsValid_checks_format(string slug, bool expected) =>
        Assert.Equal(expected, SlugGenerator.IsValid(slug));
}
