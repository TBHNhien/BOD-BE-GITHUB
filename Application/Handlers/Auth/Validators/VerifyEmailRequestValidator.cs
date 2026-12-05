using Application.Handlers.Auth.Commands;
using FluentValidation;

namespace Application.Handlers.Auth.Validators;

public class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator()
    {
        RuleFor(x => x.VerifyToken)
            .NotEmpty();
    }
}
