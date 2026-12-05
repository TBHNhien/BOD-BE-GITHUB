using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProjectPhase;

public class CreateProjectPhaseCommandValidator : AbstractValidator<CreateProjectPhaseCommand>
{
    public CreateProjectPhaseCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectPhaseRequestValidator(creating: true));
    }
}
