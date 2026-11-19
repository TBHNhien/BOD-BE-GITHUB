using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetLatestProjectFinance;

public class GetLatestProjectFinanceQueryValidator : AbstractValidator<GetLatestProjectFinanceQuery>
{
    public GetLatestProjectFinanceQueryValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
