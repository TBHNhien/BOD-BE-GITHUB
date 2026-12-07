using FluentValidation;

namespace Application.Handlers.AccountingDocumentCategories.Queries.GetAccountingDocumentCategories;

public class GetAccountingDocumentCategoriesQueryValidator : AbstractValidator<GetAccountingDocumentCategoriesQuery>
{
    public GetAccountingDocumentCategoriesQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(200);
    }
}
