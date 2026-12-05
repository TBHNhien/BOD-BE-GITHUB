using Application.Handlers.CompanyExpenseCategories.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.Commands.UpdateCompanyExpenseCategory;

public class UpdateCompanyExpenseCategoryCommandValidator : AbstractValidator<UpdateCompanyExpenseCategoryCommand>
{
    public UpdateCompanyExpenseCategoryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new CompanyExpenseCategoryWriteRequestValidator());
    }
}
