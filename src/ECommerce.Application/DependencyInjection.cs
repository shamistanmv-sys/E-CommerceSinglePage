using ECommerce.Application.Catalog.Categories;
using ECommerce.Application.Catalog.Products;
using ECommerce.Application.Contact;
using ECommerce.Application.Dashboard;
using ECommerce.Application.Settings;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);

        // Catalog module
        services.AddScoped<ICategoryTreeProvider, CategoryTreeProvider>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductImageService, ProductImageService>();

        // Contact module
        services.AddScoped<IContactService, ContactService>();

        // Admin dashboard
        services.AddScoped<IDashboardService, DashboardService>();

        // Site settings (theme colour, ...)
        services.AddScoped<ISiteSettingsService, SiteSettingsService>();

        return services;
    }
}
