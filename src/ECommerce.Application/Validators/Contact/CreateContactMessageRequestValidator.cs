using ECommerce.Application.Dtos.Contact;
using ECommerce.Domain.Contact;
using FluentValidation;

namespace ECommerce.Application.Validators.Contact;

public sealed class CreateContactMessageRequestValidator : AbstractValidator<CreateContactMessageRequest>
{
    private const int MessageMinLength = 10;

    public CreateContactMessageRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithErrorCode("Contact.NameRequired")
            .MaximumLength(ContactMessage.NameMaxLength).WithErrorCode("Validation.NameMaxLength");
        RuleFor(x => x.Email)
            .NotEmpty().WithErrorCode("Validation.EmailRequired")
            .EmailAddress().WithErrorCode("Validation.EmailInvalid")
            .MaximumLength(ContactMessage.EmailMaxLength).WithErrorCode("Contact.EmailTooLong");
        RuleFor(x => x.Phone)
            .MaximumLength(ContactMessage.PhoneMaxLength).WithErrorCode("Contact.PhoneTooLong")
            .Matches(@"^[0-9+()\-\s]*$").WithErrorCode("Contact.PhoneFormat");
        RuleFor(x => x.Subject)
            .MaximumLength(ContactMessage.SubjectMaxLength).WithErrorCode("Contact.SubjectMaxLength");
        RuleFor(x => x.Message)
            .NotEmpty().WithErrorCode("Contact.MessageRequired")
            .MinimumLength(MessageMinLength).WithErrorCode("Contact.MessageMinLength")
            .MaximumLength(ContactMessage.MessageMaxLength).WithErrorCode("Contact.MessageMaxLength");
    }
}
