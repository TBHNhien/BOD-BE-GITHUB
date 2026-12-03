using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.PreviewProjectAddendum;

public class PreviewProjectAddendumQueryValidator : AbstractValidator<PreviewProjectAddendumQuery>
{
    public PreviewProjectAddendumQueryValidator() => Include(new ProjectDocumentActionValidator());
}
