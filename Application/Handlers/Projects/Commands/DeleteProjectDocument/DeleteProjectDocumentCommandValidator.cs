using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Commands.DeleteProjectDocument;

public class DeleteProjectDocumentCommandValidator : AbstractValidator<DeleteProjectDocumentCommand>
{
    public DeleteProjectDocumentCommandValidator()
    {
        Include(new ProjectDossierMutationValidator());
        RuleFor(x => x.DocumentId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
