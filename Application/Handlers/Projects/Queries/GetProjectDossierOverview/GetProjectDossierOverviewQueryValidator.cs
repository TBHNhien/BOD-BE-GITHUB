using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectDossierOverview;

public class GetProjectDossierOverviewQueryValidator : AbstractValidator<GetProjectDossierOverviewQuery>
{
    public GetProjectDossierOverviewQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.DocumentId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.DocumentId.HasValue);
        RuleFor(x => x.VersionId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.VersionId.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).Must((r, p) => (p - 1L) * r.PageSize <= int.MaxValue);
        RuleFor(x => x.Q).MaximumLength(200);
        RuleFor(x => x.Status).MaximumLength(50);
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate).When(x => x.FromDate.HasValue && x.ToDate.HasValue);
    }
}
