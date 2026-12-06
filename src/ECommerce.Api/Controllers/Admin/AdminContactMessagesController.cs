using ECommerce.Application.Common.Models;
using ECommerce.Application.Dtos.Contact;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers.Admin;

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
