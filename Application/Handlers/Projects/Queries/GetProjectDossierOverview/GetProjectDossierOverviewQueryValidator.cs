using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectDossierOverview;

public class GetProjectDossierOverviewQueryValidator : AbstractValidator<GetProjectDossierOverviewQuery>
{
    public GetProjectDossierOverviewQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
