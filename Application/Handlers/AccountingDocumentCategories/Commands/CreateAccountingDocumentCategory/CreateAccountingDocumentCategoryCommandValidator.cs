using FluentValidation;

namespace Application.Handlers.AccountingDocumentCategories.Commands.CreateAccountingDocumentCategory;

public class CreateAccountingDocumentCategoryCommandValidator : AbstractValidator<CreateAccountingDocumentCategoryCommand>
{
    public CreateAccountingDocumentCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
