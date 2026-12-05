using Application.Common.Extensions;
using Application.Handlers.Auth.Commands;
using FluentValidation;

namespace Application.Handlers.Auth.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).ValidLoginEmail();
        RuleFor(x => x.Password).ValidAccountPassword();
    }
}
