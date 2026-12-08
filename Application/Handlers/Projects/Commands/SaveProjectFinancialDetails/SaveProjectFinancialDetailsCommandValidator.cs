using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Commands.SaveProjectFinancialDetails;

public class SaveProjectFinancialDetailsCommandValidator : AbstractValidator<SaveProjectFinancialDetailsCommand>
{
    public SaveProjectFinancialDetailsCommandValidator()
    {
        Include(new ProjectDossierMutationValidator());

        RuleFor(x => x.CostBreakdown).NotNull();
        When(x => x.CostBreakdown != null, () =>
        {
            RuleFor(x => x.CostBreakdown!.Notes).MaximumLength(2000);
            RuleFor(x => x.CostBreakdown!.Items).NotNull().Must(items => items != null && items.All(i => i != null) && items.Select(i => i.Category).Distinct().Count() == items.Count);
            RuleForEach(x => x.CostBreakdown!.Items).NotNull().ChildRules(v =>
            {
                v.RuleFor(x => x.Category).Must(c => new[] { "PERSONNEL", "INFRA_CLOUD", "EQUIPMENT_IOT", "OUTSOURCE", "OPERATIONS", "OTHER" }.Contains(c));
                v.RuleFor(x => x.Amount).ProjectAmount();
            });
        });
    }
}
