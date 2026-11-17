using Application.Common.Constants;
using Application.Handlers.Auth.Commands;
using FluentValidation;

namespace Application.Handlers.Auth.Validators;

public class ResendVerificationEmailRequestValidator : AbstractValidator<ResendVerificationEmailRequest>
{
    public ResendVerificationEmailRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(AppConstants.MaxCommonLength);
    }
}
