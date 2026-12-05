using System.Net;
using System.Net.Http.Headers;
using System.Text;
using ECommerce.Application.Catalog.Products;

namespace ECommerce.Tests.Integration;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProductImageUploadTests(ApiFactory factory)
{
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static byte[] FakePng(int size = 64)
    {
        var bytes = new byte[size];
        PngHeader.CopyTo(bytes, 0);
        return bytes;
    }

    private static MultipartFormDataContent Files(params (string Name, byte[] Content, string ContentType)[] files)
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, content, contentType) in files)
        {
            var part = new ByteArrayContent(content);
            part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(part, "files", name);
        }

        return form;
    }

    [Fact]
    public async Task Valid_images_are_stored_first_becomes_main_and_files_are_served()
    {
        using var client = factory.CreateAdminClient();
        var category = await CatalogAdminTests.CreateCategoryAsync(client);
        var product = await CatalogAdminTests.CreateProductAsync(client, category.Id);

        var response = await client.PostAsync($"/api/admin/products/{product.Id}/images",
            Files(("first.png", FakePng(), "image/png"), ("second.png", FakePng(), "image/png")));

        var images = await response.ReadAsAsync<List<ProductImageDto>>(HttpStatusCode.OK);
        Assert.Equal(2, images.Count);
        Assert.Single(images, i => i.IsMain);
        Assert.All(images, i => Assert.StartsWith("/uploads/products/", i.Url));
        Assert.All(images, i => Assert.EndsWith(".png", i.Url));

        // The stored file is reachable as a static file.
        var file = await client.GetAsync(images[0].Url);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal(FakePng(), await file.Content.ReadAsByteArrayAsync());

        // Make the second image the main one.
        var second = images.Single(i => !i.IsMain);
        var afterSetMain = await (await client.PutAsync(
                $"/api/admin/products/{product.Id}/images/{second.Id}/main", content: null))
            .ReadAsAsync<List<ProductImageDto>>(HttpStatusCode.OK);
        Assert.True(afterSetMain.Single(i => i.Id == second.Id).IsMain);
        Assert.Single(afterSetMain, i => i.IsMain);

        // Delete one image; its file is removed from storage.
        var remaining = await (await client.DeleteAsync($"/api/admin/products/{product.Id}/images/{second.Id}"))
            .ReadAsAsync<List<ProductImageDto>>(HttpStatusCode.OK);
        Assert.Single(remaining);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(second.Url)).StatusCode);
    }

    [Fact]
    public async Task Renamed_non_image_file_returns_415()
    {
        using var client = factory.CreateAdminClient();
        var category = await CatalogAdminTests.CreateCategoryAsync(client);
        var product = await CatalogAdminTests.CreateProductAsync(client, category.Id);

        var response = await client.PostAsync($"/api/admin/products/{product.Id}/images",
            Files(("script.png", Encoding.UTF8.GetBytes("MZ this is not an image"), "image/png")));

        await response.AssertProblemAsync(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task Disallowed_extension_returns_415()
    {
        using var client = factory.CreateAdminClient();
        var category = await CatalogAdminTests.CreateCategoryAsync(client);
        var product = await CatalogAdminTests.CreateProductAsync(client, category.Id);

        var response = await client.PostAsync($"/api/admin/products/{product.Id}/images",
            Files(("vector.svg", Encoding.UTF8.GetBytes("<svg onload=\"alert(1)\"></svg>"), "image/svg+xml")));

        await response.AssertProblemAsync(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task File_over_5_mb_returns_413()
    {
        using var client = factory.CreateAdminClient();
        var category = await CatalogAdminTests.CreateCategoryAsync(client);
        var product = await CatalogAdminTests.CreateProductAsync(client, category.Id);

        var response = await client.PostAsync($"/api/admin/products/{product.Id}/images",
            Files(("huge.png", FakePng(5 * 1024 * 1024 + 1), "image/png")));

        await response.AssertProblemAsync(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task Request_without_files_returns_400()
    {
        using var client = factory.CreateAdminClient();
        var category = await CatalogAdminTests.CreateCategoryAsync(client);
        var product = await CatalogAdminTests.CreateProductAsync(client, category.Id);

        var response = await client.PostAsync($"/api/admin/products/{product.Id}/images",
            new MultipartFormDataContent { { new StringContent("nothing"), "note" } });

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("files", problem.Errors.Keys);
    }

    [Fact]
    public async Task Upload_for_unknown_product_returns_404()
    {
        using var client = factory.CreateAdminClient();

        var response = await client.PostAsync($"/api/admin/products/{Guid.NewGuid()}/images",
            Files(("a.png", FakePng(), "image/png")));

        await response.AssertProblemAsync(HttpStatusCode.NotFound);
    }
}
