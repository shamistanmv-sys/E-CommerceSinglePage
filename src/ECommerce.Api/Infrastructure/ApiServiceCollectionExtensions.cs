using System.Threading.RateLimiting;
using ECommerce.Api.Localization;
using ECommerce.Application.Common.Options;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace ECommerce.Api.Infrastructure;

internal static class ApiServiceCollectionExtensions
{
    public const string CorsPolicy = "Frontend";
    public const string LoginRateLimit = "login";
    public const string ContactRateLimit = "contact";

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.SectionName));
        services.Configure<FileUploadOptions>(configuration.GetSection(FileUploadOptions.SectionName));

        AddLocalization(services, configuration);

        services
            .AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                // Model binding errors (malformed JSON, wrong types) use the same ProblemDetails shape.
                options.InvalidModelStateResponseFactory = context =>
                {
                    var messages = context.HttpContext.RequestServices.GetRequiredService<IMessageLocalizer>();
                    var problem = new ValidationProblemDetails(context.ModelState)
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = messages["Problem.Validation"],
                        Detail = messages["Problem.InvalidFormat"],
                    };
                    return new BadRequestObjectResult(problem);
                };
            });

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            };
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        AddCors(services, configuration);
        AddRateLimiting(services);
        AddSwagger(services);

        services.AddHealthChecks();
        return services;
    }

    /// <summary>
    /// The response language follows the Accept-Language header (the web app sends its current language).
    /// Supported languages come from configuration, so a new language needs no code change.
    /// </summary>
    private static void AddLocalization(IServiceCollection services, IConfiguration configuration)
    {
        services.AddLocalization();
        services.AddSingleton<IMessageLocalizer, MessageLocalizer>();
        services.AddSingleton<ICurrentLanguage, CurrentLanguage>();

        services.Configure<LanguageOptions>(configuration.GetSection(LanguageOptions.SectionName));
        services.AddOptions<RequestLocalizationOptions>()
            .Configure<IOptions<LanguageOptions>>((options, languageOptions) =>
            {
                var languages = languageOptions.Value;
                var cultures = languages.SupportedLanguages.Length > 0 ? languages.SupportedLanguages : [languages.DefaultLanguage];

                options.SetDefaultCulture(languages.DefaultLanguage)
                    .AddSupportedCultures(cultures)
                    .AddSupportedUICultures(cultures);
                options.ApplyCurrentCultureToResponseHeaders = true;
                // Only the header: no query string / cookie switching for an API.
                options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
            });
    }

    private static void AddCors(IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(CorsPolicy, policy =>
        {
            if (origins.Length > 0)
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
        }));
    }

    private static void AddRateLimiting(IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                var requestServices = context.HttpContext.RequestServices;
                var problems = requestServices.GetRequiredService<IProblemDetailsService>();
                var messages = requestServices.GetRequiredService<IMessageLocalizer>();
                await problems.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = messages["Problem.TooManyRequests"],
                        Detail = messages["Problem.TooManyRequestsDetail"],
                    },
                });
            };

            options.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));

            options.AddPolicy(ContactRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) }));
        });
    }

    private static void AddSwagger(IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "E-Commerce API",
                Version = "v1",
                Description = "Public catalog, authentication and administration endpoints. " +
                              "Send Accept-Language (e.g. az, en) to choose the language of error messages.",
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken from the POST /api/auth/login response.",
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });
    }
}
