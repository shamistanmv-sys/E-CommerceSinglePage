namespace ECommerce.Application.Dtos.Contact;

public sealed record CreateContactMessageRequest(string Name, string Email, string? Phone, string? Subject, string Message);
