namespace ECommerce.Application.Dtos.Auth;

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, CurrentUserDto User);
