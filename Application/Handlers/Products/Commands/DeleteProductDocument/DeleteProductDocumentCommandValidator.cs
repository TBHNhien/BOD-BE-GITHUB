using FluentValidation;

namespace Application.Handlers.Products.Commands.DeleteProductDocument;

public class DeleteProductDocumentCommandValidator : AbstractValidator<DeleteProductDocumentCommand>
{
    public DeleteProductDocumentCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.DocumentId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
