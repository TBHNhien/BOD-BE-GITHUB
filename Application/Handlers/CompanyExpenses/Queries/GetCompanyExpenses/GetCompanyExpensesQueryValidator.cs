using Application.Common.Constants;
using Application.Handlers.CompanyExpenses.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenses;

public class GetCompanyExpensesQueryValidator : AbstractValidator<GetCompanyExpensesQuery>
{
    public GetCompanyExpensesQueryValidator()
    {
        RuleFor(x => x.Filter).SetValidator(new CompanyExpenseFilterValidator());
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage(_ => MessageConstants.Validation.PageOutOfRange);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.SortBy).Must(value => value is "periodstart" or "amount" or "category")
            .WithMessage("SortBy must be periodStart, amount or category.");
        RuleFor(x => x.SortDir).Must(value => value is "asc" or "desc")
            .WithMessage(_ => MessageConstants.Validation.InvalidSortDirection);
    }
}
