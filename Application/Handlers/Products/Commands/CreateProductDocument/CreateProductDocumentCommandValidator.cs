using FluentValidation;

namespace Application.Handlers.Products.Commands.CreateProductDocument;

public class CreateProductDocumentCommandValidator : AbstractValidator<CreateProductDocumentCommand>
{
    public CreateProductDocumentCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255).Must(x => !string.IsNullOrWhiteSpace(x));
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.FileAttachmentId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
