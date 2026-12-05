using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;

public class GetCrmStatusBreakdownQueryValidator : AbstractValidator<GetCrmStatusBreakdownQuery>
{
    public GetCrmStatusBreakdownQueryValidator()
    {
        RuleFor(x => x)
            .Must(x => x.FromDate!.Value <= x.ToDate!.Value)
            .WithMessage(_ => MessageConstants.Customer.ToDateAfterFromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);

        RuleFor(x => x.OwnerUserId)
            .GreaterThan(0UL)
            .WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.OwnerUserId.HasValue);

        RuleFor(x => x.IndustryId)
            .GreaterThan(0UL)
            .WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.IndustryId.HasValue);
    }
}
