using FluentValidation;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptions;

public class GetSaasSubscriptionsQueryValidator : AbstractValidator<GetSaasSubscriptionsQuery>
{
    public GetSaasSubscriptionsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.PartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.SaasCategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
