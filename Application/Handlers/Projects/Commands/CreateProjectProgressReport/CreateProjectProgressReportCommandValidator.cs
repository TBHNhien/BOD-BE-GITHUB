using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommandValidator : AbstractValidator<CreateProjectProgressReportCommand>
{
    public CreateProjectProgressReportCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProgressPercent).NotNull().InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.ScheduleStatus).NotEmpty().IsEnumName(typeof(ScheduleStatus), caseSensitive: true);
        RuleFor(x => x.Summary).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Blockers).MaximumLength(4000);
    }
}
