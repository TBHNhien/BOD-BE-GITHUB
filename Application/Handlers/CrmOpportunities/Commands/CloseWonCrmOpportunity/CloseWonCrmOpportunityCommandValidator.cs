using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;

public class CloseWonCrmOpportunityCommandValidator : AbstractValidator<CloseWonCrmOpportunityCommand>
{
    public CloseWonCrmOpportunityCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.FinalValue).GreaterThanOrEqualTo(0).When(x => x.FinalValue.HasValue);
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
        RuleFor(x => x.AccountCount).GreaterThanOrEqualTo(1)
            .WithMessage("AccountCount must be at least 1.")
            .When(x => x.AccountCount.HasValue);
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
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true).When(x => x.Cost.HasValue);
        RuleFor(x => x.CommissionAmount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.CostNote).MaximumLength(1000)
            .Must(n => !n!.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("CostNote"))
            .When(x => x.CostNote != null);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
