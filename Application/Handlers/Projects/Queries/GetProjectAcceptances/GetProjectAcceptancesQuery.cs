using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectAcceptances;

public class GetProjectAcceptancesQuery : ProjectDossierListFilter, IRequest<AppResponse<PaginationResponse<ProjectAcceptanceResponse>>>
{
    public ulong ProjectId { get; set; }
    public ulong? DocumentId { get; set; }
    public ulong? VersionId { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
