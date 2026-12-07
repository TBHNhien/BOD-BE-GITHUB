using FluentValidation;

namespace Application.Handlers.AccountingDocumentCategories.Commands.DeleteAccountingDocumentCategory;

public class DeleteAccountingDocumentCategoryCommandValidator : AbstractValidator<DeleteAccountingDocumentCategoryCommand>
{
    public DeleteAccountingDocumentCategoryCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);
    }
}
