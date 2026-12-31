using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.DocumentFolders.Commands.CreateDocumentFolder;

public class CreateDocumentFolderCommandValidator : AbstractValidator<CreateDocumentFolderCommand>
{
    public CreateDocumentFolderCommandValidator()
    {
        RuleFor(x => x.ParentId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.ParentId.HasValue);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.Description).MaximumLength(500)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));
        RuleFor(x => x.Icon).MaximumLength(50)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Icon"));
        RuleFor(x => x.AccessLevel).IsInEnum();
        RuleFor(x => x.Language).IsInEnum();
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
