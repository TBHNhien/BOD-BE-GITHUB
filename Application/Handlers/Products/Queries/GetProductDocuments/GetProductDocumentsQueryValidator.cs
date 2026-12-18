using FluentValidation;

namespace Application.Handlers.Products.Queries.GetProductDocuments;

public class GetProductDocumentsQueryValidator : AbstractValidator<GetProductDocumentsQuery>
{
    public GetProductDocumentsQueryValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        When(x => x.Type.HasValue, () => RuleFor(x => x.Type).IsInEnum());
    }
}
