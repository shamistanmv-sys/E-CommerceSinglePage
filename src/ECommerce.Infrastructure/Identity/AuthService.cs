using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Validation;
using ECommerce.Application.Dtos.Auth;
using ECommerce.Application.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure.Identity;

internal sealed class AuthService(
    UserManager<AppUser> userManager,
    JwtTokenGenerator tokenGenerator,
    TimeProvider timeProvider,
    IValidator<LoginRequest> loginValidator,
    IValidator<ChangePasswordRequest> changePasswordValidator,
    ILogger<AuthService> logger) : IAuthService
{
    // One generic message for every failure, so the API does not reveal which emails exist.
    private const string InvalidCredentials = "Auth.InvalidCredentials";
    private const string UserNotFound = "Auth.UserNotFound";

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.EnsureValidAsync(request, cancellationToken);

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            throw new AuthenticationFailedException(InvalidCredentials);

        if (await userManager.IsLockedOutAsync(user))
        {
            logger.LogWarning("Login attempt for locked out user {UserId}", user.Id);
            throw new AuthenticationFailedException("Auth.LockedOut");
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            logger.LogWarning("Failed login for user {UserId}", user.Id);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = timeProvider.GetUtcNow();
        await userManager.UpdateAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var (token, expiresAt) = tokenGenerator.Create(user, roles);

        logger.LogInformation("User {UserId} logged in", user.Id);
        return new AuthResponse(token, expiresAt, ToDto(user, roles));
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new AuthenticationFailedException(UserNotFound);
        var roles = await userManager.GetRolesAsync(user);
        return ToDto(user, roles);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await changePasswordValidator.EnsureValidAsync(request, cancellationToken);

        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new AuthenticationFailedException(UserNotFound);

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                throw new RequestValidationException("currentPassword", "Auth.CurrentPasswordWrong");

            logger.LogInformation("Password change rejected by Identity: {Codes}", string.Join(", ", result.Errors.Select(e => e.Code)));
            throw new RequestValidationException("newPassword", "Auth.PasswordRejected");
        }

        logger.LogInformation("User {UserId} changed password", user.Id);
    }

    private static CurrentUserDto ToDto(AppUser user, IEnumerable<string> roles) =>
        new(user.Id, user.Email ?? string.Empty, user.FullName, roles.ToList());
}
