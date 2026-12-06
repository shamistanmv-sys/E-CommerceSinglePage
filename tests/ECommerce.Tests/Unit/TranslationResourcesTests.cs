using System.Collections;
using System.Globalization;
using System.Resources;
using ECommerce.Api.Resources;

namespace ECommerce.Tests.Unit;

/// <summary>Every language file must contain exactly the same keys as the default (Azerbaijani) one.</summary>
public sealed class TranslationResourcesTests
{
    private static readonly ResourceManager Resources =
        new(typeof(SharedResource).FullName!, typeof(SharedResource).Assembly);

    private static HashSet<string> Keys(CultureInfo culture) =>
        Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>()
            .Select(e => (string)e.Key)
            .ToHashSet();

    [Theory]
    [InlineData("en")]
    [InlineData("ru")]
    public void Language_has_the_same_keys_as_default(string culture)
    {
        var expected = Keys(CultureInfo.InvariantCulture);
        var actual = Keys(CultureInfo.GetCultureInfo(culture));

        Assert.NotEmpty(expected);
        Assert.Empty(expected.Except(actual)); // missing translations
        Assert.Empty(actual.Except(expected)); // stale keys
    }

    [Fact]
    public void Resolves_text_by_culture()
    {
        Assert.Equal("Tapılmadı", Resources.GetString("Problem.NotFound", CultureInfo.GetCultureInfo("az")));
        Assert.Equal("Not found", Resources.GetString("Problem.NotFound", CultureInfo.GetCultureInfo("en")));
        Assert.Equal("Не найдено", Resources.GetString("Problem.NotFound", CultureInfo.GetCultureInfo("ru")));
    }
}
