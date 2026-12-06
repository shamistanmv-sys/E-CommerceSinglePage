namespace ECommerce.Application.Dtos.Contact;

public sealed record ContactMessageQuery(bool? IsRead = null, int? Page = null, int? PageSize = null);
