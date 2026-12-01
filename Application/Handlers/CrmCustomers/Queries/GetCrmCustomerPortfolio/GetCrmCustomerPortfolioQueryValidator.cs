using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;

public class GetCrmCustomerPortfolioQueryValidator : AbstractValidator<GetCrmCustomerPortfolioQuery>
{
    public GetCrmCustomerPortfolioQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
    }
}
