using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Queries.PreviewProjectAcceptance;

public class PreviewProjectAcceptanceQueryValidator : AbstractValidator<PreviewProjectAcceptanceQuery>
{
    public PreviewProjectAcceptanceQueryValidator() => Include(new ProjectDocumentActionValidator());
}
