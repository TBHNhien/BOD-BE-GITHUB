using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.CloseLostCrmOpportunity;

public class CloseLostCrmOpportunityCommandValidator : AbstractValidator<CloseLostCrmOpportunityCommand>
{
    public CloseLostCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.LostReason).NotEmpty().MaximumLength(1000);
    }
}
