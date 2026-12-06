using ECommerce.Application.Dtos.Auth;
using FluentValidation;

namespace ECommerce.Application.Validators.Auth;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("Validation.EmailRequired")
            .EmailAddress().WithErrorCode("Validation.EmailInvalid");
        RuleFor(x => x.Password).NotEmpty().WithErrorCode("Auth.PasswordRequired");
    }
}
