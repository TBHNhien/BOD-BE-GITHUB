using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDossierOverview;

public class GetProjectDossierOverviewQuery : IRequest<AppResponse<object>>
{
    public ulong ProjectId { get; set; }
    public int? Year { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
