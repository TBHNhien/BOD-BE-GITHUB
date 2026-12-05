using Application.Handlers.CompanyExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseSummary;

public class GetCompanyExpenseSummaryQueryValidator : AbstractValidator<GetCompanyExpenseSummaryQuery>
{
    public GetCompanyExpenseSummaryQueryValidator()
    {
        RuleFor(x => x.Filter).SetValidator(new CompanyExpenseFilterValidator());
    }
}
