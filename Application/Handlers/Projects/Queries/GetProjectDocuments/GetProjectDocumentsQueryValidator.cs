using FluentValidation;
namespace Application.Handlers.Projects.Queries.GetProjectDocuments;

public class GetProjectDocumentsQueryValidator : AbstractValidator<GetProjectDocumentsQuery>
{ public GetProjectDocumentsQueryValidator() { RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue); } }
