using Application.Handlers.ResourceRoles.DTOs;
using FluentValidation;

namespace Application.Handlers.ResourceRoles.Commands.CreateResourceRole;

public class CreateResourceRoleCommandValidator : AbstractValidator<CreateResourceRoleCommand>
{
    public CreateResourceRoleCommandValidator()
    {
        Include(new ResourceRoleWriteRequestValidator());
    }
}
