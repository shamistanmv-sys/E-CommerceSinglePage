using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerce.Application.Constants;
using ECommerce.Application.Dtos.Auth;
using ECommerce.Infrastructure.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ECommerce.Tests.Integration;

/// <summary>
/// Hosts the real API in memory against a dedicated PostgreSQL test database.
/// The database is dropped and re-created from migrations once per test run.
/// </summary>
/// <remarks>
/// Connection string: environment variable <c>ECOMMERCE_TEST_DB</c>, otherwise a local default.
/// The database name must contain "test" — it is deleted on every run.
/// One instance is shared by all integration tests (Serilog's bootstrap logger can only be frozen once per process).
/// </remarks>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "AdminPass12345";
    public const string UserEmail = "user@test.local";
    public const string UserPassword = "UserPass12345";

    private const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=ecommerce_test;Username=postgres;Password=postgres";

    private readonly string _uploadsRoot =
        Path.Combine(Path.GetTempPath(), "ecommerce-tests", Guid.NewGuid().ToString("N"));

    private string _adminToken = string.Empty;
    private string _userToken = string.Empty;

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("ECOMMERCE_TEST_DB") is { Length: > 0 } value ? value : DefaultConnectionString;

    public string UploadsRoot => _uploadsRoot;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": user-secrets and appsettings.Development.json are not loaded.
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:Issuer", "ecommerce-api");
        builder.UseSetting("Jwt:Audience", "ecommerce-web");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-signing-key-0123456789-abcdef");
        builder.UseSetting("Jwt:AccessTokenMinutes", "60");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false"); // done in InitializeAsync
        builder.UseSetting("Seed:Enabled", "true");
        builder.UseSetting("Seed:SampleCatalog", "true");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Storage:Local:RootPath", _uploadsRoot);
        builder.UseSetting("Swagger:Enabled", "false");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
    }

    public async Task InitializeAsync()
    {
        await RecreateDatabaseAsync();

        // Starting the host runs the seeder (roles, admin, sample catalog).
        _ = Server;

        await CreateUserAsync(UserEmail, UserPassword, "Regular User");

        _adminToken = await LoginAsync(AdminEmail, AdminPassword);
        _userToken = await LoginAsync(UserEmail, UserPassword);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        try
        {
            if (Directory.Exists(_uploadsRoot))
                Directory.Delete(_uploadsRoot, recursive: true);
        }
        catch (IOException)
        {
            // Temp folder cleanup is best effort.
        }
    }

    public HttpClient CreateAnonymousClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <summary>Client authenticated as the seeded administrator.</summary>
    public HttpClient CreateAdminClient() => CreateClientWithToken(_adminToken);

    /// <summary>Client authenticated as a user without the Admin role.</summary>
    public HttpClient CreateUserClient() => CreateClientWithToken(_userToken);

    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Note: the login endpoint is rate limited (10 requests per minute) — keep calls to a minimum.</summary>
    public async Task<string> LoginAsync(string email, string password)
    {
        using var client = CreateAnonymousClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.AccessToken;
    }

    /// <summary>Creates a user without any role.</summary>
    public async Task CreateUserAsync(string email, string password, string fullName)
    {
        await using var scope = Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await userManager.CreateAsync(
            new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName },
            password);

        if (!result.Succeeded)
            throw new InvalidOperationException(
                "Test user could not be created: " + string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    private static async Task RecreateDatabaseAsync()
    {
        var database = new NpgsqlConnectionStringBuilder(ConnectionString).Database ?? string.Empty;
        if (!database.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Refusing to drop database '{database}': the test database name must contain 'test'.");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            .Options;

        await using var db = new AppDbContext(options, TimeProvider.System);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Integration";
}
