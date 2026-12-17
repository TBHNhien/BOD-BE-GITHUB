using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.CreateCrmOpportunity;

public class CreateCrmOpportunityCommandValidator : AbstractValidator<CreateCrmOpportunityCommand>
{
    public CreateCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x)
            .Must(x => (x.PartnerId.HasValue && x.PartnerId.Value > 0) || (x.LeadId.HasValue && x.LeadId.Value > 0))
            .WithMessage(_ => MessageConstants.Crm.CustomerRequired);
        RuleFor(x => x.OpportunityType).IsInEnum();
        RuleFor(x => x.NeedDescription)
            .Must(CrmLeadNeedTypeExtensions.IsValidOrEmpty)
            .WithMessage(_ => MessageConstants.Crm.InvalidNeedDescription);
        RuleFor(x => x.Stage).IsInEnum().Must(s => s.IsActiveOpen())
            .WithMessage(_ => MessageConstants.Crm.OpportunityMustStartOpen);
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
