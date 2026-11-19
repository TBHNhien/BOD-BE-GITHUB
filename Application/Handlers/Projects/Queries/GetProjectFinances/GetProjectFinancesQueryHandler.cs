using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectFinances;

public class GetProjectFinancesQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectFinancesQuery, AppResponse<IPaginate<ProjectFinanceResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectFinanceResponse>>> Handle(
        GetProjectFinancesQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<IPaginate<ProjectFinanceResponse>>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var snapshots = await projectRepository.GetProjectFinancesAsync(
            request.Id, request.Page, request.PageSize, cancellationToken);
        return AppResponse<IPaginate<ProjectFinanceResponse>>.Success(snapshots);
    }
}
