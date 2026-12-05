using Application.Handlers.Projects.DTOs;
using FluentValidation;
namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommandValidator : AbstractValidator<CreateProjectProgressReportCommand>
{
    public CreateProjectProgressReportCommandValidator()
    {
        Include(new ProjectProgressInputValidator());
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
    }
}
