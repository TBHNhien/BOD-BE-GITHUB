using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQueryValidator : AbstractValidator<GetProjectsQuery>
{
    public GetProjectsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported pagination range.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Q).MaximumLength(2000);
        RuleFor(x => x.Status).IsEnumName(typeof(ProjectStatus));
        RuleFor(x => x.ScheduleStatus).IsEnumName(typeof(ScheduleStatus));
        RuleFor(x => x.ManagerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.IndustryId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.IndustryId.HasValue);
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);
        RuleFor(x => x.SortBy)
            .Must(value => value is "updatedat" or "code" or "name" or "progresspercent" or "startdate" or "plannedacceptancedate")
            .WithMessage("SortBy must be updatedAt, code, name, progressPercent, startDate or plannedAcceptanceDate.");
        RuleFor(x => x.SortDir).Must(value => value is "asc" or "desc")
            .WithMessage("SortDir must be asc or desc.");
    }
}
