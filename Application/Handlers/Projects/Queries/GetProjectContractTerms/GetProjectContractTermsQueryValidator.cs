using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectContractTerms;

public class GetProjectContractTermsQueryValidator : AbstractValidator<GetProjectContractTermsQuery>
{
    public GetProjectContractTermsQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
