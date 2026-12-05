using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPhaseFinances;

public class GetProjectPhaseFinancesQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetProjectPhaseFinancesQuery, AppResponse<IPaginate<ProjectPhaseFinanceResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectPhaseFinanceResponse>>> Handle(GetProjectPhaseFinancesQuery request, CancellationToken cancellationToken)
    {
        if (await projects.GetPhaseAsync(request.ProjectId, request.PhaseId, cancellationToken) == null)
            return AppResponse<IPaginate<ProjectPhaseFinanceResponse>>.Fail(
                MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound);
        var contract = await projects.GetContractAsync(request.ProjectId, cancellationToken);
        var finances = await projects.GetPhaseFinancesAsync(request.PhaseId, contract?.Currency, request.Page,
            request.PageSize, cancellationToken);
        return AppResponse<IPaginate<ProjectPhaseFinanceResponse>>.Success(finances);
    }
}
