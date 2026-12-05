using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Validation;
using ECommerce.Domain.Settings;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ECommerce.Application.Settings;

/// <summary>Public, site-wide settings (read by every visitor).</summary>
public sealed record SiteSettingsDto(string BrandColor);

public sealed record UpdateSiteSettingsRequest(string BrandColor);

public sealed class UpdateSiteSettingsRequestValidator : AbstractValidator<UpdateSiteSettingsRequest>
{
    public UpdateSiteSettingsRequestValidator()
    {
        RuleFor(x => x.BrandColor)
            .NotEmpty().WithMessage("Rəngi seçin.")
            .Matches("^#[0-9a-fA-F]{6}$").WithMessage("Rəng #RRGGBB formatında olmalıdır (məs. #F26B1D).");
    }
}

public interface ISiteSettingsService
{
    Task<SiteSettingsDto> GetAsync(CancellationToken cancellationToken);
    Task<SiteSettingsDto> UpdateAsync(UpdateSiteSettingsRequest request, CancellationToken cancellationToken);
}

internal sealed class SiteSettingsService(
    IApplicationDbContext db,
    IMemoryCache cache,
    IValidator<UpdateSiteSettingsRequest> validator) : ISiteSettingsService
{
    public const string DefaultBrandColor = "#F26B1D";

    private const string BrandColorKey = "theme.brandColor";
    private const string CacheKey = "site-settings";

    public async Task<SiteSettingsDto> GetAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            var values = await db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);
            return new SiteSettingsDto(values.GetValueOrDefault(BrandColorKey, DefaultBrandColor));
        }) ?? new SiteSettingsDto(DefaultBrandColor);

    public async Task<SiteSettingsDto> UpdateAsync(UpdateSiteSettingsRequest request, CancellationToken cancellationToken)
    {
        await validator.EnsureValidAsync(request, cancellationToken);

        await UpsertAsync(BrandColorKey, request.BrandColor.ToUpperInvariant(), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        cache.Remove(CacheKey);
        return await GetAsync(cancellationToken);
    }

    private async Task UpsertAsync(string key, string value, CancellationToken cancellationToken)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
            db.SiteSettings.Add(new SiteSetting(key, value));
        else
            setting.SetValue(value);
    }
}
