using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetLatestProjectPhaseFinance;

public class GetLatestProjectPhaseFinanceQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetLatestProjectPhaseFinanceQuery, AppResponse<ProjectPhaseFinanceResponse?>>
{
    public async Task<AppResponse<ProjectPhaseFinanceResponse?>> Handle(GetLatestProjectPhaseFinanceQuery request, CancellationToken cancellationToken)
    {
        if (await projects.GetPhaseAsync(request.ProjectId, request.PhaseId, cancellationToken) == null)
            return AppResponse<ProjectPhaseFinanceResponse?>.Fail(
                MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound);
        var snapshot = await projects.GetLatestPhaseFinanceAsync(request.PhaseId, cancellationToken, request.AsOfDate);
        if (snapshot == null)
            return AppResponse<ProjectPhaseFinanceResponse?>.Success(null);
        var contract = await projects.GetContractAsync(request.ProjectId, cancellationToken);
        return AppResponse<ProjectPhaseFinanceResponse?>.Success(ProjectPhaseFinanceResponse.From(snapshot, contract?.Currency));
    }
}
