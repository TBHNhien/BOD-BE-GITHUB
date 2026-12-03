using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectSowVersion;

public class GetProjectSowVersionQuery : ProjectDossierListFilter, IRequest<AppResponse<ProjectSowVersionResponse>>
{
    public ulong ProjectId { get; set; }
    public ulong? DocumentId { get; set; }
    public ulong? VersionId { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
