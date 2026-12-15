using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Queries.GetAccountingDocuments;

public class GetAccountingDocumentsQueryValidator : AbstractValidator<GetAccountingDocumentsQuery>
{
    public GetAccountingDocumentsQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.CategoryId).GreaterThan(0UL).When(x => x.CategoryId.HasValue);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.Search).MaximumLength(200);
        RuleFor(x => x.ParentDocumentId).GreaterThan(0UL).LessThanOrEqualTo((ulong)long.MaxValue)
            .When(x => x.ParentDocumentId.HasValue);
        RuleFor(x => x.ParentDocumentId).Null().When(x => x.RootOnly);
    }
}
