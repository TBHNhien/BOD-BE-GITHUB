using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.TransitionProjectSow;

public class TransitionProjectSowCommandValidator : AbstractValidator<TransitionProjectSowCommand>
{
    public TransitionProjectSowCommandValidator() => Include(new ProjectDocumentActionValidator());
}
