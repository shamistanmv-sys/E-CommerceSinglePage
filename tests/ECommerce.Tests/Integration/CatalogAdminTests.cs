using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Catalog.Categories;
using ECommerce.Application.Catalog.Products;
using ECommerce.Application.Common.Models;

namespace ECommerce.Tests.Integration;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CatalogAdminTests(ApiFactory factory)
{
    // Unique per test run, so tests never collide on slugs or SKUs.
    private static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    [Fact]
    public async Task Category_lifecycle_create_update_child_and_delete_rules()
    {
        using var client = factory.CreateAdminClient();

        // Create a root category; the slug is generated from the Azerbaijani name.
        var name = Unique("Bağ alətləri");
        var create = await client.PostAsJsonAsync("/api/admin/categories",
            new UpsertCategoryRequest(name, null, "Təsvir", null, null));
        var root = await create.ReadAsAsync<AdminCategoryDto>(HttpStatusCode.Created);
        Assert.NotNull(create.Headers.Location);
        Assert.Equal(name, root.Name);
        Assert.StartsWith("bag-aletleri-", root.Slug);
        Assert.Null(root.ParentId);

        // Add a subcategory.
        var child = await (await client.PostAsJsonAsync("/api/admin/categories",
                new UpsertCategoryRequest(Unique("Bel və kürəklər"), null, null, root.Id, null)))
            .ReadAsAsync<AdminCategoryDto>(HttpStatusCode.Created);
        Assert.Equal(root.Id, child.ParentId);

        // A category cannot be moved under its own descendant.
        var cycle = await client.PutAsJsonAsync($"/api/admin/categories/{root.Id}",
            new UpsertCategoryRequest(root.Name, null, null, child.Id, null));
        var cycleProblem = await cycle.AssertValidationProblemAsync();
        Assert.Contains("parentId", cycleProblem.Errors.Keys);

        // Update keeps the slug when the name does not change.
        var updated = await (await client.PutAsJsonAsync($"/api/admin/categories/{root.Id}",
                new UpsertCategoryRequest(root.Name, null, "Yeni təsvir", null, 5, IsActive: false)))
            .ReadAsAsync<AdminCategoryDto>(HttpStatusCode.OK);
        Assert.Equal(root.Slug, updated.Slug);
        Assert.Equal("Yeni təsvir", updated.Description);
        Assert.Equal(5, updated.SortOrder);
        Assert.False(updated.IsActive);
        Assert.Equal(1, updated.ChildCount);

        // A category with subcategories cannot be deleted.
        await (await client.DeleteAsync($"/api/admin/categories/{root.Id}")).AssertProblemAsync(HttpStatusCode.Conflict);

        // Delete the child first, then the parent.
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/admin/categories/{child.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/admin/categories/{root.Id}")).StatusCode);

        await (await client.GetAsync($"/api/admin/categories/{root.Id}")).AssertProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Category_with_unknown_parent_is_rejected()
    {
        using var client = factory.CreateAdminClient();

        var response = await client.PostAsJsonAsync("/api/admin/categories",
            new UpsertCategoryRequest(Unique("Yetim"), null, null, Guid.NewGuid(), null));

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("parentId", problem.Errors.Keys);
    }

    [Fact]
    public async Task Category_with_empty_name_is_rejected()
    {
        using var client = factory.CreateAdminClient();

        var response = await client.PostAsJsonAsync("/api/admin/categories",
            new UpsertCategoryRequest("", null, null, null, null));

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("name", problem.Errors.Keys);
    }

    [Fact]
    public async Task Product_lifecycle_create_publish_update_and_delete()
    {
        using var admin = factory.CreateAdminClient();
        using var anonymous = factory.CreateAnonymousClient();
        var category = await CreateCategoryAsync(admin);

        // Create.
        var sku = $"TST-{Guid.NewGuid().ToString("N")[..8]}";
        var request = new UpsertProductRequest(
            Unique("Test drel"), null, sku, category.Id, "Qısa təsvir", "Uzun təsvir",
            Price: 100m, DiscountPrice: 80m, StockQuantity: 5);
        var created = await (await admin.PostAsJsonAsync("/api/admin/products", request))
            .ReadAsAsync<AdminProductDto>(HttpStatusCode.Created);
        Assert.Equal(sku.ToUpperInvariant(), created.Sku); // SKUs are stored normalized (upper case)
        Assert.Equal(category.Id, created.CategoryId);
        Assert.Equal(80m, created.DiscountPrice);

        // Visible on the public site by slug.
        var details = await (await anonymous.GetAsync($"/api/products/{created.Slug}"))
            .ReadAsAsync<ProductDetailsDto>(HttpStatusCode.OK);
        Assert.Equal(created.Id, details.Id);
        Assert.True(details.InStock);
        Assert.Equal(category.Slug, details.Category.Slug);

        // A category that still has products cannot be deleted.
        await (await admin.DeleteAsync($"/api/admin/categories/{category.Id}")).AssertProblemAsync(HttpStatusCode.Conflict);

        // Deactivate: hidden from the public site, still visible to the admin.
        var hidden = await (await admin.PutAsJsonAsync($"/api/admin/products/{created.Id}",
                request with { IsActive = false, DiscountPrice = null }))
            .ReadAsAsync<AdminProductDto>(HttpStatusCode.OK);
        Assert.False(hidden.IsActive);
        Assert.Null(hidden.DiscountPrice);
        await (await anonymous.GetAsync($"/api/products/{created.Slug}")).AssertProblemAsync(HttpStatusCode.NotFound);

        var adminList = await admin.GetFromJsonAsync<PagedResult<AdminProductListItemDto>>(
            $"/api/admin/products?q={sku}");
        Assert.NotNull(adminList);
        Assert.Contains(adminList.Items, p => p.Id == created.Id);

        // Delete.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/products/{created.Id}")).StatusCode);
        await (await admin.GetAsync($"/api/admin/products/{created.Id}")).AssertProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Product_discount_must_be_lower_than_price()
    {
        using var client = factory.CreateAdminClient();
        var category = await CreateCategoryAsync(client);

        var response = await client.PostAsJsonAsync("/api/admin/products", new UpsertProductRequest(
            Unique("Bahalı endirim"), null, $"TST-{Guid.NewGuid().ToString("N")[..8]}", category.Id, null, null,
            Price: 50m, DiscountPrice: 60m, StockQuantity: 1));

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("discountPrice", problem.Errors.Keys);
    }

    [Fact]
    public async Task Product_sku_must_be_unique()
    {
        using var client = factory.CreateAdminClient();
        var category = await CreateCategoryAsync(client);
        var sku = $"TST-{Guid.NewGuid().ToString("N")[..8]}";

        var first = await client.PostAsJsonAsync("/api/admin/products", new UpsertProductRequest(
            Unique("Birinci"), null, sku, category.Id, null, null, Price: 10m, DiscountPrice: null, StockQuantity: 1));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/admin/products", new UpsertProductRequest(
            Unique("İkinci"), null, sku, category.Id, null, null, Price: 10m, DiscountPrice: null, StockQuantity: 1));

        var problem = await second.AssertValidationProblemAsync();
        Assert.Contains("sku", problem.Errors.Keys);
    }

    [Fact]
    public async Task Product_with_unknown_category_is_rejected()
    {
        using var client = factory.CreateAdminClient();

        var response = await client.PostAsJsonAsync("/api/admin/products", new UpsertProductRequest(
            Unique("Kateqoriyasız"), null, $"TST-{Guid.NewGuid().ToString("N")[..8]}", Guid.NewGuid(), null, null,
            Price: 10m, DiscountPrice: null, StockQuantity: 1));

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("categoryId", problem.Errors.Keys);
    }

    internal static async Task<AdminCategoryDto> CreateCategoryAsync(HttpClient adminClient)
    {
        var response = await adminClient.PostAsJsonAsync("/api/admin/categories",
            new UpsertCategoryRequest(Unique("Test kateqoriya"), null, null, null, null));
        return await response.ReadAsAsync<AdminCategoryDto>(HttpStatusCode.Created);
    }

    internal static async Task<AdminProductDto> CreateProductAsync(HttpClient adminClient, Guid categoryId)
    {
        var response = await adminClient.PostAsJsonAsync("/api/admin/products", new UpsertProductRequest(
            Unique("Test məhsul"), null, $"TST-{Guid.NewGuid().ToString("N")[..8]}", categoryId, null, null,
            Price: 25m, DiscountPrice: null, StockQuantity: 3));
        return await response.ReadAsAsync<AdminProductDto>(HttpStatusCode.Created);
    }
}
