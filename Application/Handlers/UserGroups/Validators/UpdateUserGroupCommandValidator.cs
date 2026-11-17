using Application.Common.Constants;
using Application.Handlers.UserGroups.Commands.UpdateUserGroup;
using FluentValidation;

namespace Application.Handlers.UserGroups.Validators;

public class UpdateUserGroupCommandValidator : AbstractValidator<UpdateUserGroupCommand>
{
    public UpdateUserGroupCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.Description)
            .MaximumLength(AppConstants.MaxUncommonLength);

        RuleFor(x => x.UserIds)
            .NotEmpty();

        RuleFor(x => x.RoleIds)
            .NotEmpty();
    }
}
