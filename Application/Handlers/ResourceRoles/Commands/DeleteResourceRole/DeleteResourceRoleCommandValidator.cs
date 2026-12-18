using FluentValidation;

namespace Application.Handlers.ResourceRoles.Commands.DeleteResourceRole;

public class DeleteResourceRoleCommandValidator : AbstractValidator<DeleteResourceRoleCommand>
{
    public DeleteResourceRoleCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
