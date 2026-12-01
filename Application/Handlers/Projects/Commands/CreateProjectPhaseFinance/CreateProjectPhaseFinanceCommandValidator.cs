using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProjectPhaseFinance;

public class CreateProjectPhaseFinanceCommandValidator : AbstractValidator<CreateProjectPhaseFinanceCommand>
{
    public CreateProjectPhaseFinanceCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectPhaseFinanceRequestValidator());
    }
}
