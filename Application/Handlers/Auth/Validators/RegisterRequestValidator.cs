using Application.Common.Constants;
using Application.Common.Extensions;
using Application.Handlers.Auth.Commands;
using FluentValidation;

namespace Application.Handlers.Auth.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.Email).ValidLoginEmail();
        RuleFor(x => x.Password).ValidAccountPassword();

        RuleFor(x => x.FirstName)
            .MaximumLength(AppConstants.MaxCommonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.FirstName));

        RuleFor(x => x.LastName)
            .MaximumLength(AppConstants.MaxCommonLength)
            .When(x => !string.IsNullOrWhiteSpace(x.LastName));
    }
}
