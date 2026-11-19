using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectProgressReports;

public class GetProjectProgressReportsQueryValidator : AbstractValidator<GetProjectProgressReportsQuery>
{
    public GetProjectProgressReportsQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .Must((request, page) => (page - 1L) * request.PageSize <= int.MaxValue)
            .WithMessage("The requested page exceeds the supported pagination range.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
