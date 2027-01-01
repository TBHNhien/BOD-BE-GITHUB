using Application.Common.Constants;
using Application.Handlers.Users.Commands.UpdateUserCommand;
using FluentValidation;
using System.Text.RegularExpressions;

namespace Application.Handlers.Users.Validators;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .Must(BeValidPhoneNumber)
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage(_ => MessageConstants.User.InvalidPhoneNumber);

        RuleFor(x => x.Birthday)
            .Must(x => !x.HasValue || x.Value.Date <= DateTime.UtcNow.Date)
            .WithMessage(_ => MessageConstants.User.BirthdayInvalid);

        RuleFor(x => x.Gender)
            .Must(x => !x.HasValue || Enum.IsDefined(x.Value))
            .WithMessage(_ => MessageConstants.User.GenderInvalid);

        RuleFor(x => x.Salutation)
            .IsInEnum()
            .WithMessage(_ => MessageConstants.User.SalutationInvalid);

        RuleFor(x => x.Cccd)
            .MaximumLength(32)
            .When(x => !string.IsNullOrWhiteSpace(x.Cccd));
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
