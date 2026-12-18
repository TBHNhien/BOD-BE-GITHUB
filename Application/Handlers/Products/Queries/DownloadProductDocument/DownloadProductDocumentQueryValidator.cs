using FluentValidation;

namespace Application.Handlers.Products.Queries.DownloadProductDocument;

public class DownloadProductDocumentQueryValidator : AbstractValidator<DownloadProductDocumentQuery>
{
    public DownloadProductDocumentQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.FileId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
