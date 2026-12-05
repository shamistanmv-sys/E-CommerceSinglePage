using ECommerce.Application.Common.Models;
using ECommerce.Application.Contact;
using ECommerce.Application.Dashboard;
using ECommerce.Application.Settings;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

[Route("api/admin/dashboard")]
[Tags("Admin: Dashboard")]
public sealed class AdminDashboardController(IDashboardService dashboard) : AdminControllerBase
{
    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken cancellationToken) => dashboard.GetAsync(cancellationToken);
}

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

[Route("api/admin/contact-messages")]
[Tags("Admin: Contact messages")]
public sealed class AdminContactMessagesController(IContactService contact) : AdminControllerBase
{
    [HttpGet]
    public Task<PagedResult<ContactMessageDto>> GetList([FromQuery] ContactMessageQuery query, CancellationToken cancellationToken) =>
        contact.GetListAsync(query, cancellationToken);

    [HttpPut("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await contact.MarkAsReadAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await contact.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
