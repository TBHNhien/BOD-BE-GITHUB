using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductDocumentDetails;

public class GetProductDocumentDetailsQueryValidator : AbstractValidator<GetProductDocumentDetailsQuery>
{
    public GetProductDocumentDetailsQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.DocumentId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
