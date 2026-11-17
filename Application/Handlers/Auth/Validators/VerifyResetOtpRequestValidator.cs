using Application.Handlers.Auth.Commands;
using FluentValidation;

namespace Application.Handlers.Auth.Validators;

public class VerifyResetOtpRequestValidator : AbstractValidator<VerifyResetOtpRequest>
{
    public VerifyResetOtpRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.OtpCode)
            .NotEmpty()
            .Length(4);
    }
}
