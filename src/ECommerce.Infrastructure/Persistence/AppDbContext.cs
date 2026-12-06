using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Common;
using ECommerce.Domain.Contact;
using ECommerce.Domain.Settings;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ECommerce.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider timeProvider)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IApplicationDbContext
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Trigram indexes for substring search (LIKE '%...%'); a trusted extension since PostgreSQL 13.
        builder.HasPostgresExtension("pg_trgm");
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg)
        {
            // Translate provider-specific constraint errors into application errors here,
            // so database details never leak into upper layers.
            throw pg.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => new ConflictException("Database.UniqueViolation"),
                PostgresErrorCodes.ForeignKeyViolation => new ConflictException("Database.ForeignKeyViolation"),
                PostgresErrorCodes.CheckViolation => new ConflictException("Database.CheckViolation"),
                _ => ex
            };
        }
    }

    private void ApplyTimestamps()
    {
        var now = timeProvider.GetUtcNow();

        foreach (var entry in ChangeTracker.Entries<IAuditable>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ProductImage>().Where(e => e.State == EntityState.Added))
            entry.Entity.CreatedAt = now;

        foreach (var entry in ChangeTracker.Entries<ContactMessage>().Where(e => e.State == EntityState.Added))
            entry.Entity.CreatedAt = now;

        foreach (var entry in ChangeTracker.Entries<SiteSetting>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified))
            entry.Entity.UpdatedAt = now;

        foreach (var entry in ChangeTracker.Entries<AppUser>().Where(e => e.State == EntityState.Added))
            entry.Entity.CreatedAt = now;
    }
}
