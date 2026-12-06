using ECommerce.Application.Dtos.Settings;
using FluentValidation;

namespace ECommerce.Application.Validators.Settings;

public sealed class UpdateSiteSettingsRequestValidator : AbstractValidator<UpdateSiteSettingsRequest>
{
    public UpdateSiteSettingsRequestValidator()
    {
        RuleFor(x => x.BrandColor)
            .NotEmpty().WithErrorCode("Settings.ColorRequired")
            .Matches("^#[0-9a-fA-F]{6}$").WithErrorCode("Settings.ColorFormat");
    }
}
