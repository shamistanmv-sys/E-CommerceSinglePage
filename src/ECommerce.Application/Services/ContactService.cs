using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Dtos.Contact;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Contact;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Services;

internal sealed class ContactService(IApplicationDbContext db, IValidator<CreateContactMessageRequest> validator) : IContactService
{
    public async Task CreateAsync(CreateContactMessageRequest request, CancellationToken cancellationToken)
    {
        await validator.EnsureValidAsync(request, cancellationToken);
        db.ContactMessages.Add(new ContactMessage(request.Name, request.Email, request.Phone, request.Subject, request.Message));
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<PagedResult<ContactMessageDto>> GetListAsync(ContactMessageQuery query, CancellationToken cancellationToken)
    {
        var messages = db.ContactMessages.AsNoTracking();
        if (query.IsRead.HasValue)
            messages = messages.Where(m => m.IsRead == query.IsRead.Value);

        return messages
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new ContactMessageDto(m.Id, m.Name, m.Email, m.Phone, m.Subject, m.Message, m.IsRead, m.CreatedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var message = await FindAsync(id, cancellationToken);
        message.MarkAsRead();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var message = await FindAsync(id, cancellationToken);
        db.ContactMessages.Remove(message);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ContactMessage> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.ContactMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
        ?? throw new NotFoundException("NotFound.ContactMessage", ("Key", id));
}
