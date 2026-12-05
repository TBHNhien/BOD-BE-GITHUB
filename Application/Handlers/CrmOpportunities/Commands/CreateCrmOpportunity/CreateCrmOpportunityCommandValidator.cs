using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.CreateCrmOpportunity;

public class CreateCrmOpportunityCommandValidator : AbstractValidator<CreateCrmOpportunityCommand>
{
    public CreateCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(250);
        RuleFor(x => x.OpportunityType).IsInEnum();
        RuleFor(x => x.Stage).IsInEnum().Must(s => s.IsOpen())
            .WithMessage("Stage phải thuộc 4 giai đoạn mở (DISCOVERY, EVALUATION, PROPOSAL, NEGOTIATION).");
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
