using Application.Common.Localization;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmCustomers.Commands.CreateCrmCrossSell;

public class CreateCrmCrossSellCommandValidator : AbstractValidator<CreateCrmCrossSellCommand>
{
    public CreateCrmCrossSellCommandValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0ul);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.OpportunityType)
            .IsInEnum()
            .Must(t => t is CrmOpportunityType.CROSS_SELL or CrmOpportunityType.UPSELL)
            .WithMessage(_ => L.Get("Crm_OpportunityTypeCrossOrUpsell"));
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
