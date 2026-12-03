using FluentValidation;

namespace Application.Handlers.Projects.Queries.DownloadProjectDocument;

public class DownloadProjectDocumentQueryValidator : AbstractValidator<DownloadProjectDocumentQuery>
{
    public DownloadProjectDocumentQueryValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.FileId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
