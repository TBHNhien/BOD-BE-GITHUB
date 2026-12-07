using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Queries.GetExecutiveAccountingDocuments;

public class GetExecutiveAccountingDocumentsQueryValidator : AbstractValidator<GetExecutiveAccountingDocumentsQuery>
{
    public GetExecutiveAccountingDocumentsQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
    }
}
