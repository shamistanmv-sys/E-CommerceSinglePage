using ECommerce.Application.Dtos.Settings;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

[Route("api/admin/settings")]
[Tags("Admin: Settings")]
public sealed class AdminSettingsController(ISiteSettingsService settings) : AdminControllerBase
{
    /// <summary>Updates site-wide settings (theme colour).</summary>
    [HttpPut]
    [ProducesResponseType<SiteSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<SiteSettingsDto> Update(UpdateSiteSettingsRequest request, CancellationToken cancellationToken) =>
        settings.UpdateAsync(request, cancellationToken);
}
