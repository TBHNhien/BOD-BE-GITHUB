using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunity;

public class UpdateCrmOpportunityCommandValidator : AbstractValidator<UpdateCrmOpportunityCommand>
{
    public UpdateCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.NeedDescription)
            .Must(CrmLeadNeedTypeExtensions.IsValidOrEmpty)
            .WithMessage(_ => MessageConstants.Crm.InvalidNeedDescription);
        RuleFor(x => x.OpportunityType).IsInEnum();
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Probability).InclusiveBetween(0, 100);
        RuleFor(x => x.SaasSubscriptionId).GreaterThan(0UL).When(x => x.SaasSubscriptionId.HasValue);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
