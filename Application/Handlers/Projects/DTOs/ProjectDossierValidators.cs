using FluentValidation;
namespace Application.Handlers.Projects.DTOs;

public class ProjectDossierMutationValidator : AbstractValidator<ProjectDossierMutation>
{
    public ProjectDossierMutationValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Reason).MaximumLength(2000);
    }
}
public class ProjectFinanceUpdateValidator : AbstractValidator<ProjectFinanceUpdateRequest>
{
    public ProjectFinanceUpdateValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ReportDate).NotNull();
        RuleFor(x => x.BudgetCost).ProjectAmount(); RuleFor(x => x.ActualCostCumulative).ProjectAmount();
        RuleFor(x => x.EstimatedRemainingCost).ProjectAmount(); RuleFor(x => x.RecognizedRevenueCumulative).ProjectAmount();
        RuleFor(x => x.ReceivedAmountCumulative).ProjectAmount(); RuleFor(x => x.PaidCostCumulative).ProjectAmount();
        RuleFor(x => x.ChangedFields).NotEmpty(); RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
