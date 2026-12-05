using Application.Handlers.CompanyExpenseCategories.DTOs;
using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.Commands.CreateCompanyExpenseCategory;

public class CreateCompanyExpenseCategoryCommandValidator : AbstractValidator<CreateCompanyExpenseCategoryCommand>
{
    public CreateCompanyExpenseCategoryCommandValidator()
    {
        Include(new CompanyExpenseCategoryWriteRequestValidator());
    }
}
