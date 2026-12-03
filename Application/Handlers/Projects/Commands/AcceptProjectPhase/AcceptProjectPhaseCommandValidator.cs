using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.AcceptProjectPhase;

public class AcceptProjectPhaseCommandValidator : AbstractValidator<AcceptProjectPhaseCommand>
{
    public AcceptProjectPhaseCommandValidator() => Include(new ProjectPhaseAcceptanceValidator());
}
