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
            .WithMessage(MessageConstants.User.PasswordRequired);

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage(MessageConstants.User.PasswordRequired)
            .Length(8, 16)
            .WithMessage(MessageConstants.User.PasswordLength)
            .Must(p => !p.Contains(' '))
            .WithMessage(MessageConstants.User.PasswordNoWhitespace)
            .Matches(@"[A-Z]")
            .WithMessage(MessageConstants.User.PasswordRequireUpper)
            .Matches(@"[a-z]")
            .WithMessage(MessageConstants.User.PasswordRequireLower)
            .Matches(@"\d")
            .WithMessage(MessageConstants.User.PasswordRequireDigit)
            .Matches(@"[\W_]")
            .WithMessage(MessageConstants.User.PasswordRequireSpecial);

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty()
            .WithMessage(MessageConstants.User.ConfirmPasswordRequired)
            .Equal(x => x.NewPassword)
            .WithMessage(MessageConstants.User.ConfirmPasswordNotMatch);

        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}
