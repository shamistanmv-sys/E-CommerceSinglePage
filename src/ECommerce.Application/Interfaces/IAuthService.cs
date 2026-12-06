using ECommerce.Application.Dtos.Auth;

namespace ECommerce.Application.Interfaces;

/// <summary>Authentication use cases. Implemented in the infrastructure layer (ASP.NET Core Identity + JWT).</summary>
public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}
