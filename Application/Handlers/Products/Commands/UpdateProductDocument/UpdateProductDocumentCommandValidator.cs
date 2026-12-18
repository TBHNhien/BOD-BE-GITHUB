using FluentValidation;

namespace Application.Handlers.Products.Commands.UpdateProductDocument;

public class UpdateProductDocumentCommandValidator : AbstractValidator<UpdateProductDocumentCommand>
{
    public UpdateProductDocumentCommandValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.DocumentId).InclusiveBetween(1UL, (ulong)long.MaxValue);

        When(x => x.Specifies(nameof(UpdateProductDocumentCommand.Type)), () =>
            RuleFor(x => x.Type).NotNull().IsInEnum());

        When(x => x.Specifies(nameof(UpdateProductDocumentCommand.DisplayName)), () =>
            RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(255).Must(x => !string.IsNullOrWhiteSpace(x)));

        When(x => x.Specifies(nameof(UpdateProductDocumentCommand.Notes)), () =>
            RuleFor(x => x.Notes).MaximumLength(2000));

        When(x => x.Specifies(nameof(UpdateProductDocumentCommand.FileAttachmentId)), () =>
            RuleFor(x => x.FileAttachmentId).NotNull().InclusiveBetween(1UL, (ulong)long.MaxValue));

        When(x => x.Specifies(nameof(UpdateProductDocumentCommand.AllowAiRead)), () =>
            RuleFor(x => x.AllowAiRead).NotNull());
    }
}
