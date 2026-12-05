using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetLatestProjectPhaseFinance;

public class GetLatestProjectPhaseFinanceQuery : IRequest<AppResponse<ProjectPhaseFinanceResponse?>>
{
    public DateOnly? AsOfDate { get; set; }
    public ulong ProjectId { get; set; }
    public ulong PhaseId { get; set; }
}
