using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommandValidator : AbstractValidator<UpdateCrmOpportunityStageCommand>
{
    public UpdateCrmOpportunityStageCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.Stage).IsInEnum();
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0).When(x => x.ExpectedValue.HasValue);
        RuleFor(x => x.ProjectName).MaximumLength(200);
        RuleFor(x => x.ProjectDescription).MaximumLength(2000);
        RuleFor(x => x.ManagerUserId).GreaterThan(0UL).When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.CustomerName).MaximumLength(200);
        RuleFor(x => x.TaxCode).MaximumLength(50);
        RuleFor(x => x.LostReason)
            .NotEmpty()
            .MaximumLength(1000)
            .When(x => x.Stage == CrmPipelineStage.CLOSED_LOST)
            .WithMessage("Vui lòng nhập lý do thất bại (lostReason) khi chuyển sang CLOSED_LOST.");
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
