using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseFinances;

public class GetProjectPhaseFinancesQuery : IRequest<AppResponse<IPaginate<ProjectPhaseFinanceResponse>>>
{
    public ulong ProjectId { get; set; }
    public ulong PhaseId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
