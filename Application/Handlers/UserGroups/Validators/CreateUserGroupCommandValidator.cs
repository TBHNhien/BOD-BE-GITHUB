using Application.Common.Constants;
using Application.Handlers.UserGroups.Commands.CreateUserGroup;
using FluentValidation;

namespace Application.Handlers.UserGroups.Validators;

public class CreateUserGroupCommandValidator : AbstractValidator<CreateUserGroupCommand>
{
    public CreateUserGroupCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.Description)
            .MaximumLength(AppConstants.MaxUncommonLength);
    }
}
