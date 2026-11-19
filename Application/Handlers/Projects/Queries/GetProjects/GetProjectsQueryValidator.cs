using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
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
        Include(new ProjectFiltersValidator());
        RuleFor(x => x.Status).IsEnumName(typeof(ProjectStatus));
        RuleFor(x => x.MinContractRevenue).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.MaxContractRevenue).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true)
            .GreaterThanOrEqualTo(x => x.MinContractRevenue)
            .When(x => x.MinContractRevenue.HasValue && x.MaxContractRevenue.HasValue, ApplyConditionTo.CurrentValidator);
        RuleFor(x => x.SortBy)
            .Must(value => value is "updatedat" or "code" or "name" or "progresspercent" or "startdate" or
                "plannedacceptancedate" or "contractrevenue" or "plannedpnl" or "budgetusagepercent")
            .WithMessage("SortBy must be updatedAt, code, name, progressPercent, startDate, plannedAcceptanceDate, " +
                         "contractRevenue, plannedPnL or budgetUsagePercent.");
        RuleFor(x => x.SortDir).Must(value => value is "asc" or "desc")
            .WithMessage("SortDir must be asc or desc.");
    }
}
