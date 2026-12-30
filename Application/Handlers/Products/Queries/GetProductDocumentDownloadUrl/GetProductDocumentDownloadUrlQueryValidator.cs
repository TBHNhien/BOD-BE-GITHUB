using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductDocumentDownloadUrl;

public class GetProductDocumentDownloadUrlQueryValidator : AbstractValidator<GetProductDocumentDownloadUrlQuery>
{
    public GetProductDocumentDownloadUrlQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.FileId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
