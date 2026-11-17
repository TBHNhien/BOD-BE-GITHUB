using Application.Common.Constants;
using Application.Handlers.Roles.Commands.CreateRole;
using FluentValidation;

namespace Application.Handlers.Roles.Validators;

public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.NameEn)
            .NotEmpty()
            .MaximumLength(AppConstants.MaxCommonLength);

        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.Description)
            .MaximumLength(AppConstants.MaxUncommonLength);
    }
}
