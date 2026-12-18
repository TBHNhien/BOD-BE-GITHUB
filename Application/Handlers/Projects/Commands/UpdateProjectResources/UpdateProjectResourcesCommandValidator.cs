using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectResources;

public class UpdateProjectResourcesCommandValidator : AbstractValidator<UpdateProjectResourcesCommand>
{
    public UpdateProjectResourcesCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectResourcesValidator());
    }
}
