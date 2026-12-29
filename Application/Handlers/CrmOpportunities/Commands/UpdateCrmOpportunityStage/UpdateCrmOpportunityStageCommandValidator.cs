using Application.Common.Constants;
using Application.Common.Localization;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommandValidator : AbstractValidator<UpdateCrmOpportunityStageCommand>
{
    public UpdateCrmOpportunityStageCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
#pragma warning disable CS0618
        RuleFor(x => x.Stage)
            .IsInEnum()
            .Must(s => s != CrmPipelineStage.EVALUATION)
            .WithMessage(_ => L.Get("Crm_EvaluationStageObsolete"));
#pragma warning restore CS0618
        RuleFor(x => x.Probability).InclusiveBetween(0, 100).When(x => x.Probability.HasValue);
        RuleFor(x => x.ExpectedValue).GreaterThanOrEqualTo(0).When(x => x.ExpectedValue.HasValue);
        RuleFor(x => x.ProjectId).GreaterThan(0UL).When(x => x.ProjectId.HasValue);
        RuleFor(x => x.ProjectName).MaximumLength(200);
        RuleFor(x => x.ProjectDescription).MaximumLength(2000);
        RuleFor(x => x.ManagerUserId).GreaterThan(0UL).When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.ProvinceId).GreaterThan(0UL).When(x => x.ProvinceId.HasValue);
        RuleFor(x => x.SaasSubscriptionId).GreaterThan(0UL).When(x => x.SaasSubscriptionId.HasValue);
        RuleFor(x => x.ProductId).GreaterThan(0UL).When(x => x.ProductId.HasValue);
        RuleFor(x => x.SaasCategoryId).GreaterThan(0UL).When(x => x.SaasCategoryId.HasValue);
        RuleFor(x => x.BillingCycle).IsInEnum().When(x => x.BillingCycle.HasValue);
        RuleFor(x => x.SaasStatus).IsInEnum().When(x => x.SaasStatus.HasValue);
        RuleFor(x => x.Mrr).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true).When(x => x.Mrr.HasValue);
        RuleFor(x => x.SaasStartDate)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .When(x => x.SaasStartDate.HasValue);
        RuleFor(x => x.SaasEndDate)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .When(x => x.SaasEndDate.HasValue);
        RuleFor(x => x.SaasEndDate)
            .Must((req, end) => !req.SaasStartDate.HasValue || end!.Value >= req.SaasStartDate.Value)
            .When(x => x.SaasEndDate.HasValue)
            .WithMessage(_ => MessageConstants.Crm.SaasEndDateBeforeStartDate);
        RuleFor(x => x.CustomerName).MaximumLength(200);
        RuleFor(x => x.TaxCode).MaximumLength(50);
        RuleFor(x => x.LostReason)
            .NotEmpty()
            .MaximumLength(1000)
            .When(x => x.Stage == CrmPipelineStage.CLOSED_LOST)
            .WithMessage(_ => L.Get("Crm_LostReasonRequired"));
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
