using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProducts;

public class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported pagination range.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Search).MaximumLength(2000);
        RuleFor(x => x.Status).MaximumLength(50);
        RuleFor(x => x.PricingModel).MaximumLength(100);
        RuleFor(x => x.IndustryId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.IndustryId.HasValue);
        RuleFor(x => x.OwnerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.OwnerUserId.HasValue);
    }
}
