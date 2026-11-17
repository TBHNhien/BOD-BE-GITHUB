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
            .WithMessage(MessageConstants.User.EmailRequired)
            .EmailAddress()
            .WithMessage(MessageConstants.User.EmailInvalid);

        RuleFor(x => x.Username)
            .NotEmpty()
            .WithMessage(MessageConstants.User.UsernameRequired)
            .Matches(@"^[a-zA-Z0-9_]+$")
            .WithMessage(MessageConstants.User.UsernameInvalid);

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .WithMessage(MessageConstants.User.FirstNameRequired);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .WithMessage(MessageConstants.User.LastNameRequired);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage(MessageConstants.User.PasswordRequired)
            .MinimumLength(CredentialValidationExtensions.MinPasswordLength)
            .WithMessage(_ => MessageConstants.Credentials.PasswordTooShort)
            .MaximumLength(CredentialValidationExtensions.MaxPasswordLength)
            .WithMessage(_ => MessageConstants.Credentials.PasswordTooLong)
            .Must(x => x != null && !x.Contains(' '))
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
            .Equal(x => x.Password)
            .WithMessage(MessageConstants.User.ConfirmPasswordNotMatch);

        RuleFor(x => x.RoleIds)
            .NotEmpty()
            .WithMessage(MessageConstants.User.RoleRequired)
            .Must(x => x != null && x.Count == 1)
            .WithMessage(MessageConstants.User.OnlyOneRole);

        RuleFor(x => x.ManagerId)
            .NotEmpty()
            .WithMessage(MessageConstants.User.ManagerRequired);

        RuleFor(x => x.Status)
            .NotNull()
            .WithMessage(MessageConstants.User.StatusRequired);

        RuleFor(x => x.PhoneNumber)
            .Must(BeValidPhoneNumber)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage(MessageConstants.User.InvalidPhoneNumber);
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
