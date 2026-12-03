using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.ManageProjectDocumentFile;

public class ManageProjectDocumentFileCommandValidator : AbstractValidator<ManageProjectDocumentFileCommand>
{
    public ManageProjectDocumentFileCommandValidator() => Include(new ProjectDocumentFileValidator());
}
