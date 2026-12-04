using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetLatestProjectFinance;

public class GetLatestProjectFinanceQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetLatestProjectFinanceQuery, AppResponse<ProjectFinanceResponse?>>
{
    public async Task<AppResponse<ProjectFinanceResponse?>> Handle(
        GetLatestProjectFinanceQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<ProjectFinanceResponse?>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var snapshot = await projectRepository.GetLatestProjectFinanceAsync(
            request.Id, cancellationToken, request.AsOfDate);
        return AppResponse<ProjectFinanceResponse?>.Success(snapshot);
    }
}
