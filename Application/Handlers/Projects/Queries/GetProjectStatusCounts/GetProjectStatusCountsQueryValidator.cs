using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectStatusCounts;

public class GetProjectStatusCountsQueryValidator : AbstractValidator<GetProjectStatusCountsQuery>
{
    public GetProjectStatusCountsQueryValidator()
    {
        Include(new ProjectFiltersValidator());
    }
}
