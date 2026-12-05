using Application.Common.Constants;
using Application.Common.Extensions;
using FluentValidation;
using System.Text.RegularExpressions;
using Application.Handlers.Users.Commands.CreateUserCommand;

namespace Application.Handlers.Users.Validators;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.EmailRequired)
            .EmailAddress()
            .WithMessage(_ => MessageConstants.User.EmailInvalid);

        RuleFor(x => x.Username)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.UsernameRequired)
            .Matches(@"^[a-zA-Z0-9_]+$")
            .WithMessage(_ => MessageConstants.User.UsernameInvalid);

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.FirstNameRequired);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.LastNameRequired);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.PasswordRequired)
            .MinimumLength(CredentialValidationExtensions.MinPasswordLength)
            .WithMessage(_ => MessageConstants.Credentials.PasswordTooShort)
            .MaximumLength(CredentialValidationExtensions.MaxPasswordLength)
            .WithMessage(_ => MessageConstants.Credentials.PasswordTooLong)
            .Must(x => x != null && !x.Contains(' '))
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
            .Equal(x => x.Password)
            .WithMessage(_ => MessageConstants.User.ConfirmPasswordNotMatch);

        RuleFor(x => x.RoleIds)
            .NotEmpty()
            .WithMessage(_ => MessageConstants.User.RoleRequired)
            .Must(x => x != null && x.Count == 1)
            .WithMessage(_ => MessageConstants.User.OnlyOneRole);

        RuleFor(x => x.Status)
            .NotNull()
            .WithMessage(_ => MessageConstants.User.StatusRequired);

        RuleFor(x => x.PhoneNumber)
            .Must(BeValidPhoneNumber)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage(_ => MessageConstants.User.InvalidPhoneNumber);
    }

    protected bool BeValidPhoneNumber(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return true;

        var cleanedPhone = phoneNumber
            .Replace(" ", "")
            .Replace("-", "")
            .Replace("(", "")
            .Replace(")", "");

        return Regex.IsMatch(cleanedPhone, @"^(0|\+84|84)(3|5|7|8|9)[0-9]{8}$");
    }
}
