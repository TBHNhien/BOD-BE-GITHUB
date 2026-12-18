using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLead;

public class ConvertCrmLeadCommandValidator : AbstractValidator<ConvertCrmLeadCommand>
{
    public ConvertCrmLeadCommandValidator()
    {
        RuleFor(x => x.LeadId).GreaterThan(0ul);
        RuleFor(x => x.OpportunityName).MaximumLength(250);
        RuleFor(x => x.OpportunityType).IsInEnum();
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.ConvertedAt)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.ConvertedAt.HasValue);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
