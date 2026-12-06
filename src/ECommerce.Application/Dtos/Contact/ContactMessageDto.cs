namespace ECommerce.Application.Dtos.Contact;

public sealed record ContactMessageDto(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    string? Subject,
    string Message,
    bool IsRead,
    DateTimeOffset CreatedAt);
