using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpsertProjectContract;

public class UpsertProjectContractCommandValidator : AbstractValidator<UpsertProjectContractCommand>
{
    public UpsertProjectContractCommandValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new ProjectContractRequestValidator());
    }
}
