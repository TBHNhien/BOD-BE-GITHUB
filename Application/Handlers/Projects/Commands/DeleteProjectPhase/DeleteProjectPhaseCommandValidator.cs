using FluentValidation;

namespace Application.Handlers.Projects.Commands.DeleteProjectPhase;

public class DeleteProjectPhaseCommandValidator : AbstractValidator<DeleteProjectPhaseCommand>
{
    public DeleteProjectPhaseCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
