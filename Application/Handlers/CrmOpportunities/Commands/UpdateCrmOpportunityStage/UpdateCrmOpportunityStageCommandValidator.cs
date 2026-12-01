using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommandValidator : AbstractValidator<UpdateCrmOpportunityStageCommand>
{
    public UpdateCrmOpportunityStageCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.Stage).IsInEnum().Must(s => s.IsOpen())
            .WithMessage("Stage phải thuộc 4 giai đoạn mở (DISCOVERY, EVALUATION, PROPOSAL, NEGOTIATION).");
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0).When(x => x.ExpectedValue.HasValue);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
