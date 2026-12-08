using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Commands.SaveProjectDocument;

public class SaveProjectDocumentCommandValidator : AbstractValidator<SaveProjectDocumentCommand>
{
    public SaveProjectDocumentCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Reason).MaximumLength(2000);

        RuleFor(x => x.Type).NotNull().When(x => !x.DocumentId.HasValue || x.Specifies(nameof(x.Type)));
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type.HasValue);
        RuleFor(x => x.FileAttachmentId).NotNull().InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => !x.DocumentId.HasValue || x.Specifies(nameof(x.FileAttachmentId)));
        RuleFor(x => x.PhaseId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.PhaseId.HasValue);
        RuleFor(x => x.DisplayName).MaximumLength(255); RuleFor(x => x.DocumentStatus).MaximumLength(100); RuleFor(x => x.Notes).MaximumLength(2000);

    }
}
