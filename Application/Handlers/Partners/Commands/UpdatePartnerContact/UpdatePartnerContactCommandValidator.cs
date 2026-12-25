using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Partners.Commands.UpdatePartnerContact;

public class UpdatePartnerContactCommandValidator : AbstractValidator<UpdatePartnerContactCommand>
{
    public UpdatePartnerContactCommandValidator()
    {
        RuleFor(x => x.PartnerId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.ContactId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));

        RuleFor(x => x.Title)
            .MaximumLength(100)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"))
            .When(x => x.Title != null);

        RuleFor(x => x.Phone)
            .MaximumLength(32)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Phone"))
            .When(x => x.Phone != null);

        RuleFor(x => x.Email)
            .MaximumLength(254)
            .EmailAddress().WithMessage(_ => MessageConstants.Credentials.EmailInvalid)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Email"))
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"))
            .When(x => x.Notes != null);
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
