using ECommerce.Api.Infrastructure;
using ECommerce.Application.Dtos.Contact;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/contact")]
[Produces("application/json")]
[Tags("Public: Contact")]
public sealed class ContactController(IContactService contact) : ControllerBase
{
    /// <summary>Submits a message from the "Contact us" form.</summary>
    [HttpPost]
    [EnableRateLimiting(ApiServiceCollectionExtensions.ContactRateLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateContactMessageRequest request, CancellationToken cancellationToken)
    {
        await contact.CreateAsync(request, cancellationToken);
        return NoContent();
    }
}
