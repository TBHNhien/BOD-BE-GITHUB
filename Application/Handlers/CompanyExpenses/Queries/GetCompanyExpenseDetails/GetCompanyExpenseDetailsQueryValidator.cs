using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseDetails;

public class GetCompanyExpenseDetailsQueryValidator : AbstractValidator<GetCompanyExpenseDetailsQuery>
{
    public GetCompanyExpenseDetailsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
