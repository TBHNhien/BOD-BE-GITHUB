using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.Commands.DeleteCompanyExpenseCategory;

public class DeleteCompanyExpenseCategoryCommandValidator : AbstractValidator<DeleteCompanyExpenseCategoryCommand>
{
    public DeleteCompanyExpenseCategoryCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
