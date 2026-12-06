using ECommerce.Application.Interfaces;
using ECommerce.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // Catalog
        services.AddScoped<ICategoryTreeProvider, CategoryTreeProvider>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductImageService, ProductImageService>();

        // Contact
        services.AddScoped<IContactService, ContactService>();

        // Admin dashboard
        services.AddScoped<IDashboardService, DashboardService>();

        // Site settings (theme colour, ...)
        services.AddScoped<ISiteSettingsService, SiteSettingsService>();

        return services;
    }
}
