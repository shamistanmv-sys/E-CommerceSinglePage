using ECommerce.Application.Common.Models;
using ECommerce.Application.Dtos.Contact;

namespace ECommerce.Application.Interfaces;

public interface IContactService
{
    Task CreateAsync(CreateContactMessageRequest request, CancellationToken cancellationToken);
    Task<PagedResult<ContactMessageDto>> GetListAsync(ContactMessageQuery query, CancellationToken cancellationToken);
    Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
