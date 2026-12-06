namespace ECommerce.Application.Dtos.Auth;

public sealed record CurrentUserDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);
