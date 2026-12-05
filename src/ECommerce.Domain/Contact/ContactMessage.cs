using ECommerce.Domain.Common;

namespace ECommerce.Domain.Contact;

/// <summary>A message submitted through the public "Contact us" form.</summary>
public sealed class ContactMessage : Entity
{
    public const int NameMaxLength = 120;
    public const int EmailMaxLength = 200;
    public const int PhoneMaxLength = 40;
    public const int SubjectMaxLength = 200;
    public const int MessageMaxLength = 4000;

    private ContactMessage()
    {
    }

    public ContactMessage(string name, string email, string? phone, string? subject, string message)
    {
        Name = name.Trim();
        Email = email.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Subject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();
        Message = message.Trim();
    }

    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string? Subject { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; set; }

    public void MarkAsRead() => IsRead = true;
}
