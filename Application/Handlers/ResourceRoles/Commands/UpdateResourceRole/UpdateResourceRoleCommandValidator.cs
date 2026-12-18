using Application.Handlers.ResourceRoles.DTOs;
using FluentValidation;

namespace Application.Handlers.ResourceRoles.Commands.UpdateResourceRole;

public class UpdateResourceRoleCommandValidator : AbstractValidator<UpdateResourceRoleCommand>
{
    public UpdateResourceRoleCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ResourceRoleWriteRequestValidator());
    }
}
