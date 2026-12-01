using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectPhase;

public class UpdateProjectPhaseCommandValidator : AbstractValidator<UpdateProjectPhaseCommand>
{
    public UpdateProjectPhaseCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectPhaseRequestValidator(creating: false));
    }
}
