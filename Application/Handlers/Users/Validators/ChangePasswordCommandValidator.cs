using Application.Common.Constants;
using Application.Handlers.Users.Commands.ChangePassword;
using FluentValidation;

namespace Application.Handlers.Users.Validators;

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.PasswordRequired);

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.PasswordRequired)
            .Length(8, 16)
            .WithMessage(_ => MessageConstants.User.PasswordLength)
            .Must(p => !p.Contains(' '))
            .WithMessage(_ => MessageConstants.User.PasswordNoWhitespace)
            .Matches(@"[A-Z]")
            .WithMessage(_ => MessageConstants.User.PasswordRequireUpper)
            .Matches(@"[a-z]")
            .WithMessage(_ => MessageConstants.User.PasswordRequireLower)
            .Matches(@"\d")
            .WithMessage(_ => MessageConstants.User.PasswordRequireDigit)
            .Matches(@"[\W_]")
            .WithMessage(_ => MessageConstants.User.PasswordRequireSpecial);

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.ConfirmPasswordRequired)
            .Equal(x => x.NewPassword)
            .WithMessage(_ => MessageConstants.User.ConfirmPasswordNotMatch);

        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}
