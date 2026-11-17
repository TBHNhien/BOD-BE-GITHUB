using Application.Common.Constants;
using FluentValidation;

namespace Application.Common.Extensions;

public static class CredentialValidationExtensions
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 32;
    public const int MaxEmailLength = 256;

    public static IRuleBuilderOptions<T, string> ValidLoginEmail<T>(this IRuleBuilderInitial<T, string> rule)
    {
        return rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(_ => MessageConstants.Credentials.UsernameRequired)
            .MaximumLength(MaxEmailLength).WithMessage(_ => MessageConstants.Credentials.EmailInvalid)
            // The documented login format permits letters, digits and separating dots only.
            .Matches(@"\A[A-Za-z0-9]+(?:\.[A-Za-z0-9]+)*@[A-Za-z0-9]+(?:\.[A-Za-z0-9]+)+\z")
            .WithMessage(_ => MessageConstants.Credentials.EmailInvalid);
    }

    public static IRuleBuilderOptions<T, string> ValidAccountPassword<T>(this IRuleBuilderInitial<T, string> rule)
    {
        return rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(_ => MessageConstants.Credentials.PasswordRequired)
            .MinimumLength(MinPasswordLength).WithMessage(_ => MessageConstants.Credentials.PasswordTooShort)
            .MaximumLength(MaxPasswordLength).WithMessage(_ => MessageConstants.Credentials.PasswordTooLong)
            .Matches(@"[A-Z]").WithMessage(_ => MessageConstants.Credentials.PasswordRequireUpper)
            .Matches(@"[a-z]").WithMessage(_ => MessageConstants.Credentials.PasswordRequireLower)
            .Matches(@"[0-9]").WithMessage(_ => MessageConstants.Credentials.PasswordRequireDigit)
            .Matches(@"[\p{P}\p{S}]").WithMessage(_ => MessageConstants.Credentials.PasswordRequireSpecial)
            .Must(password => !password.Any(char.IsWhiteSpace))
            .WithMessage(_ => MessageConstants.Credentials.PasswordNoWhitespace);
    }
}
