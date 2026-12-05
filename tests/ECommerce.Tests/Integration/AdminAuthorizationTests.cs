using System.Net;
using System.Net.Http.Json;

namespace ECommerce.Tests.Integration;

/// <summary>Admin endpoints are protected on the server: 401 without a token, 403 without the Admin role.</summary>
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AdminAuthorizationTests(ApiFactory factory)
{
    private static readonly string AnyId = Guid.NewGuid().ToString();

    public static TheoryData<string, string> AdminEndpoints => new()
    {
        { "GET", "/api/admin/dashboard" },
        { "GET", "/api/admin/categories" },
        { "GET", $"/api/admin/categories/{AnyId}" },
        { "POST", "/api/admin/categories" },
        { "PUT", $"/api/admin/categories/{AnyId}" },
        { "PUT", "/api/admin/categories/order" },
        { "DELETE", $"/api/admin/categories/{AnyId}" },
        { "GET", "/api/admin/products" },
        { "GET", $"/api/admin/products/{AnyId}" },
        { "POST", "/api/admin/products" },
        { "PUT", $"/api/admin/products/{AnyId}" },
        { "DELETE", $"/api/admin/products/{AnyId}" },
        { "POST", $"/api/admin/products/{AnyId}/images" },
        { "DELETE", $"/api/admin/products/{AnyId}/images/{AnyId}" },
        { "GET", "/api/admin/contact-messages" },
        { "PUT", $"/api/admin/contact-messages/{AnyId}/read" },
        { "DELETE", $"/api/admin/contact-messages/{AnyId}" },
    };

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task Without_token_returns_401(string method, string url)
    {
        using var client = factory.CreateAnonymousClient();

        var response = await client.SendAsync(CreateRequest(method, url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task Non_admin_user_returns_403(string method, string url)
    {
        using var client = factory.CreateUserClient();

        var response = await client.SendAsync(CreateRequest(method, url));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/admin/dashboard")]
    [InlineData("/api/admin/categories")]
    [InlineData("/api/admin/products")]
    [InlineData("/api/admin/contact-messages")]
    public async Task Admin_can_read(string url)
    {
        using var client = factory.CreateAdminClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static HttpRequestMessage CreateRequest(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" && url.EndsWith("/images", StringComparison.Ordinal))
            // Upload endpoints only match multipart requests ([Consumes]); anything else would be 415, not 401/403.
            request.Content = new MultipartFormDataContent { { new StringContent("x"), "note" } };
        else if (method is "POST" or "PUT")
            request.Content = JsonContent.Create(new { });
        return request;
    }
}
