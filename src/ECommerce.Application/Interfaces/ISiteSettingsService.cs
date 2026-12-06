using ECommerce.Application.Dtos.Settings;

namespace ECommerce.Application.Interfaces;

public interface ISiteSettingsService
{
    Task<SiteSettingsDto> GetAsync(CancellationToken cancellationToken);
    Task<SiteSettingsDto> UpdateAsync(UpdateSiteSettingsRequest request, CancellationToken cancellationToken);
}
