using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDossierOverview;

public class GetProjectDossierOverviewQuery : ProjectDossierListFilter, IRequest<AppResponse<object>>
{
    public ulong ProjectId { get; set; }
    public ulong? DocumentId { get; set; }
    public ulong? VersionId { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
