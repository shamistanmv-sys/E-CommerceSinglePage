using ECommerce.Domain.Catalog;
using ECommerce.Domain.Contact;
using ECommerce.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Common.Abstractions;

/// <summary>
/// The application's view of the database. EF Core's DbContext already implements
/// the Unit of Work and Repository patterns, so no extra repository layer is added.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<ContactMessage> ContactMessages { get; }
    DbSet<SiteSetting> SiteSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
