using FluentValidation;

namespace Application.Handlers.AccountingDocumentCategories.Commands.UpdateAccountingDocumentCategory;

public class UpdateAccountingDocumentCategoryCommandValidator : AbstractValidator<UpdateAccountingDocumentCategoryCommand>
{
    public UpdateAccountingDocumentCategoryCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
