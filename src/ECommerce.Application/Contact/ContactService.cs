using ECommerce.Application.Common.Abstractions;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Models;
using ECommerce.Application.Common.Validation;
using ECommerce.Domain.Contact;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Application.Contact;

public sealed record CreateContactMessageRequest(string Name, string Email, string? Phone, string? Subject, string Message);

public sealed record ContactMessageDto(
    Guid Id, string Name, string Email, string? Phone, string? Subject, string Message, bool IsRead, DateTimeOffset CreatedAt);

public sealed record ContactMessageQuery(bool? IsRead = null, int? Page = null, int? PageSize = null);

public sealed class CreateContactMessageRequestValidator : AbstractValidator<CreateContactMessageRequest>
{
    public CreateContactMessageRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Adınızı daxil edin.")
            .MaximumLength(ContactMessage.NameMaxLength).WithMessage($"Ad maksimum {ContactMessage.NameMaxLength} simvol ola bilər.");
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email ünvanını daxil edin.")
            .EmailAddress().WithMessage("Email ünvanı düzgün deyil.")
            .MaximumLength(ContactMessage.EmailMaxLength).WithMessage("Email çox uzundur.");
        RuleFor(x => x.Phone)
            .MaximumLength(ContactMessage.PhoneMaxLength).WithMessage("Telefon nömrəsi çox uzundur.")
            .Matches(@"^[0-9+()\-\s]*$").WithMessage("Telefon nömrəsində yalnız rəqəm, +, (, ), - və boşluq ola bilər.");
        RuleFor(x => x.Subject)
            .MaximumLength(ContactMessage.SubjectMaxLength).WithMessage($"Mövzu maksimum {ContactMessage.SubjectMaxLength} simvol ola bilər.");
        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Mesajı daxil edin.")
            .MinimumLength(10).WithMessage("Mesaj ən azı 10 simvol olmalıdır.")
            .MaximumLength(ContactMessage.MessageMaxLength).WithMessage($"Mesaj maksimum {ContactMessage.MessageMaxLength} simvol ola bilər.");
    }
}

public interface IContactService
{
    Task CreateAsync(CreateContactMessageRequest request, CancellationToken cancellationToken);
    Task<PagedResult<ContactMessageDto>> GetListAsync(ContactMessageQuery query, CancellationToken cancellationToken);
    Task MarkAsReadAsync(Guid id, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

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
        ?? throw NotFoundException.For("Mesaj", id);
}
