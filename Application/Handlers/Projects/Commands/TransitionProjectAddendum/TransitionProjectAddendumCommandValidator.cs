using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.TransitionProjectAddendum;

public class TransitionProjectAddendumCommandValidator : AbstractValidator<TransitionProjectAddendumCommand>
{
    public TransitionProjectAddendumCommandValidator() => Include(new ProjectDocumentActionValidator());
}
