using Application.Common.Constants;
using Application.Handlers.Roles.Commands.UpdateRole;
using FluentValidation;

namespace Application.Handlers.Roles.Validators;

public class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.NameEn)
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.Description)
            .MaximumLength(AppConstants.MaxUncommonLength);
    }
}
