using FluentValidation;
namespace Application.Handlers.Projects.Queries.GetProjectFinancialDetails;

public class GetProjectFinancialDetailsQueryValidator : AbstractValidator<GetProjectFinancialDetailsQuery>
{ public GetProjectFinancialDetailsQueryValidator() { RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue); } }
