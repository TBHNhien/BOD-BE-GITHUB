using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.TransitionProjectAcceptance;

public class TransitionProjectAcceptanceCommandValidator : AbstractValidator<TransitionProjectAcceptanceCommand>
{
    public TransitionProjectAcceptanceCommandValidator() => Include(new ProjectDocumentActionValidator());
}
