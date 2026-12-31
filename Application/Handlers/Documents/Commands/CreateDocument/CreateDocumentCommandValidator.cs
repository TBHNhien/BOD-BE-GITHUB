using Application.Common.Constants;
using Application.Handlers.Documents.Helpers;
using FluentValidation;

namespace Application.Handlers.Documents.Commands.CreateDocument;

public class CreateDocumentCommandValidator : AbstractValidator<CreateDocumentCommand>
{
    public CreateDocumentCommandValidator()
    {
        RuleFor(x => x.FolderId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"));
        RuleFor(x => x.Summary).MaximumLength(2000)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Summary"));
        RuleFor(x => x.AccessLevel).IsInEnum();
        RuleFor(x => x.Language).IsInEnum();
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);

        RuleFor(x => x.File)
            .NotNull().WithMessage(_ => MessageConstants.Document.FileRequired)
            .DependentRules(() =>
            {
                RuleFor(x => x.File)
                    .Must(DocumentFileValidation.HasSupportedExtension)
                    .WithMessage(_ => MessageConstants.Document.FileInvalidType)
                    .Must(DocumentFileValidation.HasValidSize)
                    .WithMessage(_ => MessageConstants.Document.FileTooLarge)
                    .Must(DocumentFileValidation.HasValidContent)
                    .WithMessage(_ => MessageConstants.Document.FileInvalidContent);
            });
    }
}
