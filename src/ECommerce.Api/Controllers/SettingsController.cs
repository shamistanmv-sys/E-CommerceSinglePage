using ECommerce.Application.Dtos.Settings;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Produces("application/json")]
[Tags("Public: Settings")]
public sealed class SettingsController(ISiteSettingsService settings) : ControllerBase
{
    /// <summary>Public site settings (theme colour) — loaded by the web app on start.</summary>
    [HttpGet]
    public Task<SiteSettingsDto> Get(CancellationToken cancellationToken) => settings.GetAsync(cancellationToken);
}
