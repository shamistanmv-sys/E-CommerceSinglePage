using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Catalog.Categories;
using ECommerce.Application.Catalog.Products;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Contact;

namespace ECommerce.Tests.Integration;

/// <summary>Public endpoints work without a token. Relies on the sample catalog seeded at startup.</summary>
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PublicApiTests(ApiFactory factory)
{
    [Fact]
    public async Task Category_tree_contains_seeded_categories()
    {
        using var client = factory.CreateAnonymousClient();

        var tree = await client.GetFromJsonAsync<List<CategoryTreeDto>>("/api/categories");

        Assert.NotNull(tree);
        var hardware = Assert.Single(tree, c => c.Slug == "xirdavat");
        Assert.Contains(hardware.Children, c => c.Slug == "el-aletleri");
    }

    [Fact]
    public async Task Category_details_include_breadcrumbs()
    {
        using var client = factory.CreateAnonymousClient();

        var details = await (await client.GetAsync("/api/categories/acar-destleri"))
            .ReadAsAsync<CategoryDetailsDto>(HttpStatusCode.OK);

        Assert.Equal(new[] { "xirdavat", "el-aletleri", "acar-destleri" }, details.Breadcrumbs.Select(b => b.Slug));
    }

    [Fact]
    public async Task Unknown_category_returns_404_problem()
    {
        using var client = factory.CreateAnonymousClient();

        await (await client.GetAsync("/api/categories/yoxdur-bele-kateqoriya")).AssertProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Product_list_filters_by_parent_category_and_sorts_by_price()
    {
        using var client = factory.CreateAnonymousClient();

        var page = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?category=el-aletleri&sort=price_asc&pageSize=50");

        Assert.NotNull(page);
        Assert.NotEmpty(page.Items);
        // Products of subcategories ("Açar dəstləri") are included.
        Assert.Contains(page.Items, p => p.Category.Slug == "acar-destleri");
        Assert.All(page.Items, p => Assert.Contains(p.Category.Slug, new[] { "el-aletleri", "acar-destleri" }));

        var prices = page.Items.Select(p => p.DiscountPrice ?? p.Price).ToList();
        Assert.Equal(prices.Order(), prices);
    }

    [Fact]
    public async Task Product_list_is_paged()
    {
        using var client = factory.CreateAnonymousClient();

        var page = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?page=1&pageSize=3");

        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(3, page.PageSize);
        Assert.Equal(3, page.Items.Count);
        Assert.True(page.TotalCount > 3);
    }

    [Fact]
    public async Task Product_search_matches_name_case_insensitively()
    {
        using var client = factory.CreateAnonymousClient();

        var page = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products?q=RULETKA");

        Assert.NotNull(page);
        Assert.Contains(page.Items, p => p.Sku == "TPM-5M");
    }

    [Fact]
    public async Task Invalid_sort_returns_400()
    {
        using var client = factory.CreateAnonymousClient();

        var problem = await (await client.GetAsync("/api/products?sort=random")).AssertValidationProblemAsync();

        Assert.Contains("sort", problem.Errors.Keys);
    }

    [Fact]
    public async Task Featured_products_are_returned()
    {
        using var client = factory.CreateAnonymousClient();

        var featured = await client.GetFromJsonAsync<List<ProductListItemDto>>("/api/products/featured?take=4");

        Assert.NotNull(featured);
        Assert.NotEmpty(featured);
        Assert.True(featured.Count <= 4);
        Assert.All(featured, p => Assert.True(p.IsFeatured));
    }

    [Fact]
    public async Task Unknown_product_returns_404_problem()
    {
        using var client = factory.CreateAnonymousClient();

        await (await client.GetAsync("/api/products/yoxdur-bele-mehsul")).AssertProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Contact_message_is_validated_saved_and_visible_to_admin()
    {
        using var anonymous = factory.CreateAnonymousClient();
        var marker = Guid.NewGuid().ToString("N");

        var invalid = await anonymous.PostAsJsonAsync("/api/contact",
            new CreateContactMessageRequest("", "not-an-email", null, null, "qısa"));
        var problem = await invalid.AssertValidationProblemAsync();
        Assert.Contains("name", problem.Errors.Keys);
        Assert.Contains("email", problem.Errors.Keys);
        Assert.Contains("message", problem.Errors.Keys);

        var valid = await anonymous.PostAsJsonAsync("/api/contact",
            new CreateContactMessageRequest("Test Müştəri", "customer@test.local", "+994 50 000 00 00", "Sual",
                $"Salam, məhsul haqqında məlumat almaq istəyirəm. {marker}"));
        Assert.Equal(HttpStatusCode.NoContent, valid.StatusCode);

        using var admin = factory.CreateAdminClient();
        var messages = await admin.GetFromJsonAsync<PagedResult<ContactMessageDto>>(
            "/api/admin/contact-messages?pageSize=100");
        Assert.NotNull(messages);
        var saved = Assert.Single(messages.Items, m => m.Message.Contains(marker));
        Assert.False(saved.IsRead);
    }
}
