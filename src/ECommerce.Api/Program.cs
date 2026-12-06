using ECommerce.Api.Infrastructure;
using ECommerce.Application;
using ECommerce.Infrastructure;
using ECommerce.Infrastructure.Persistence;
using ECommerce.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/api-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration)
        .AddApi(builder.Configuration);

    var app = builder.Build();

    await InitializeDatabaseAsync(app);

    // First: everything after it (rate limits, view counter, logs) must see the real visitor IP.
    app.UseForwardedHeaders();

    // Must run before the exception handler: culture set by an inner middleware would not be visible
    // when the exception travels back out, and error messages would fall back to the default language.
    app.UseRequestLocalization();
    app.UseExceptionHandler();
    app.UseStatusCodePages(); // ProblemDetails body for empty 401/403/404 responses

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    app.Use(async (context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        await next();
    });

    app.UseSerilogRequestLogging();

    if (app.Configuration.GetValue<bool>("Swagger:Enabled"))
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "E-Commerce API v1");
            options.DocumentTitle = "E-Commerce API";
            options.EnablePersistAuthorization();
        });
    }

    // Uploaded files (local storage). Only stored image files are reachable from this folder.
    var storageOptions = app.Services.GetRequiredService<IOptions<LocalStorageOptions>>().Value;
    var storageRoot = LocalFileStorage.ResolveRootPath(storageOptions, app.Environment);
    Directory.CreateDirectory(storageRoot);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(storageRoot),
        RequestPath = storageOptions.RequestPath,
        OnPrepareResponse = ctx =>
            ctx.Context.Response.Headers.CacheControl = "public, max-age=604800",
    });

    app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

static async Task InitializeDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
    {
        logger.LogInformation("Applying database migrations...");
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    await scope.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
}

/// <summary>Exposed for integration tests (WebApplicationFactory).</summary>
public partial class Program;
