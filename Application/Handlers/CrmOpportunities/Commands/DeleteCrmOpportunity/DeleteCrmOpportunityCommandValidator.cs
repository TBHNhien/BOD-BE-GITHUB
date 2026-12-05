using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;

public class DeleteCrmOpportunityCommandValidator : AbstractValidator<DeleteCrmOpportunityCommand>
{
    public DeleteCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
