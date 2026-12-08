using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommandValidator : AbstractValidator<CloseWonCrmOpportunityCommand>
{
    public CloseWonCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.FinalValue).GreaterThanOrEqualTo(0).When(x => x.FinalValue.HasValue);
        RuleFor(x => x.ProjectName).MaximumLength(200);
        RuleFor(x => x.ProjectDescription).MaximumLength(2000);
        RuleFor(x => x.ManagerUserId).GreaterThan(0UL).When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.CustomerName).MaximumLength(200);
        RuleFor(x => x.TaxCode).MaximumLength(50);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
