using FluentValidation;

namespace ECommerce.Application.Identity;

public static class Roles
{
    public const string Admin = "Admin";

    // Future: public const string Customer = "Customer";
    public static readonly IReadOnlyCollection<string> All = [Admin];
}

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record CurrentUserDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, CurrentUserDto User);

/// <summary>Authentication use cases. Implemented in the infrastructure layer (ASP.NET Core Identity + JWT).</summary>
public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<CurrentUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email ünvanını daxil edin.")
            .EmailAddress().WithMessage("Email ünvanı düzgün deyil.");
        RuleFor(x => x.Password).NotEmpty().WithMessage("Parolu daxil edin.");
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Hazırkı parolu daxil edin.");
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Yeni parolu daxil edin.")
            .MinimumLength(10).WithMessage("Yeni parol ən azı 10 simvol olmalıdır.")
            .Matches("[A-Z]").WithMessage("Parolda ən azı bir böyük hərf olmalıdır.")
            .Matches("[a-z]").WithMessage("Parolda ən azı bir kiçik hərf olmalıdır.")
            .Matches("[0-9]").WithMessage("Parolda ən azı bir rəqəm olmalıdır.")
            .NotEqual(x => x.CurrentPassword).WithMessage("Yeni parol köhnə paroldan fərqli olmalıdır.");
    }
}
