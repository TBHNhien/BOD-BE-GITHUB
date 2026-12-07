using FluentValidation;

namespace Application.Handlers.AccountingDocuments.Queries.DownloadAccountingDocumentFile;

public class DownloadAccountingDocumentFileQueryValidator : AbstractValidator<DownloadAccountingDocumentFileQuery>
{
    public DownloadAccountingDocumentFileQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);
    }
}
