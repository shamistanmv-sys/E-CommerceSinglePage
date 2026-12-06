using System.Net;
using System.Net.Http.Json;
using ECommerce.Application.Constants;
using ECommerce.Application.Dtos.Auth;

namespace ECommerce.Tests.Integration;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AuthTests(ApiFactory factory)
{
    [Fact]
    public async Task Login_with_valid_credentials_returns_token_and_admin_role()
    {
        using var client = factory.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(ApiFactory.AdminEmail, ApiFactory.AdminPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.True(body.ExpiresAt > DateTimeOffset.UtcNow);
        Assert.Equal(ApiFactory.AdminEmail, body.User.Email);
        Assert.Contains(Roles.Admin, body.User.Roles);
    }

    [Fact]
    public async Task Login_with_unknown_email_returns_401_problem()
    {
        using var client = factory.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("nobody@test.local", "WrongPass12345"));

        await response.AssertProblemAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_with_invalid_email_returns_400_with_field_error()
    {
        using var client = factory.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("not-an-email", ""));

        var problem = await response.AssertValidationProblemAsync();
        Assert.Contains("email", problem.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
    }

    [Fact]
    public async Task Me_without_token_returns_401()
    {
        using var client = factory.CreateAnonymousClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_with_invalid_token_returns_401()
    {
        using var client = factory.CreateClientWithToken("not.a.valid.jwt");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_with_token_returns_current_user()
    {
        using var client = factory.CreateAdminClient();

        var user = await client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");

        Assert.NotNull(user);
        Assert.Equal(ApiFactory.AdminEmail, user.Email);
        Assert.Contains(Roles.Admin, user.Roles);
    }

    [Fact]
    public async Task Change_password_rejects_wrong_current_password_then_accepts_correct_one()
    {
        const string email = "password-change@test.local";
        const string oldPassword = "OldPass12345";
        const string newPassword = "NewPass67890";

        await factory.CreateUserAsync(email, oldPassword, "Password Change");
        using var client = factory.CreateClientWithToken(await factory.LoginAsync(email, oldPassword));

        var wrong = await client.PostAsJsonAsync("/api/auth/change-password",
            new ChangePasswordRequest("WrongPass12345", newPassword));
        var problem = await wrong.AssertValidationProblemAsync();
        Assert.Contains("currentPassword", problem.Errors.Keys);

        var ok = await client.PostAsJsonAsync("/api/auth/change-password",
            new ChangePasswordRequest(oldPassword, newPassword));
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        // The new password works.
        Assert.False(string.IsNullOrWhiteSpace(await factory.LoginAsync(email, newPassword)));
    }
}
