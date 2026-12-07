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
        RuleFor(x => x.Revenue).ProjectAmount(); RuleFor(x => x.ActualCost).ProjectAmount();
        RuleFor(x => x.ReceivedAmount).ProjectAmount(); RuleFor(x => x.PaidAmount).ProjectAmount();
        RuleFor(x => x.ChangedFields).NotEmpty(); RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
