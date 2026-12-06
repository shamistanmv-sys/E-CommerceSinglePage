using ECommerce.Application.Dtos.Auth;
using FluentValidation;

namespace ECommerce.Application.Validators.Auth;

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    private const int PasswordMinLength = 10;

    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithErrorCode("Auth.CurrentPasswordRequired");
        RuleFor(x => x.NewPassword)
            .NotEmpty().WithErrorCode("Auth.NewPasswordRequired")
            .MinimumLength(PasswordMinLength).WithErrorCode("Auth.NewPasswordMinLength")
            .Matches("[A-Z]").WithErrorCode("Auth.PasswordUppercase")
            .Matches("[a-z]").WithErrorCode("Auth.PasswordLowercase")
            .Matches("[0-9]").WithErrorCode("Auth.PasswordDigit")
            .NotEqual(x => x.CurrentPassword).WithErrorCode("Auth.PasswordSameAsCurrent");
    }
}
