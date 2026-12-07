using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Queries.CheckProjectPhaseContractValue;

public class CheckProjectPhaseContractValueQueryValidator : AbstractValidator<CheckProjectPhaseContractValueQuery>
{
    public CheckProjectPhaseContractValueQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.PhaseId.HasValue);
        RuleFor(x => x.ContractValue).ProjectAmount();
    }
}
