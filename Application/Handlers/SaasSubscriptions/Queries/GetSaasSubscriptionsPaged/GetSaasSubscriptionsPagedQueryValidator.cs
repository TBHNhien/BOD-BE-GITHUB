using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptionsPaged;

public class GetSaasSubscriptionsPagedQueryValidator : AbstractValidator<GetSaasSubscriptionsPagedQuery>
{
    public GetSaasSubscriptionsPagedQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.PartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.SaasCategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
