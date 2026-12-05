using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectContract;

public class GetProjectContractQueryHandler(IProjectRepository projects)
    : IRequestHandler<GetProjectContractQuery, AppResponse<ProjectContractResponse?>>
{
    public async Task<AppResponse<ProjectContractResponse?>> Handle(GetProjectContractQuery request, CancellationToken cancellationToken)
    {
        if (!await projects.AnyAsync(p => p.Id == request.ProjectId, cancellationToken))
            return AppResponse<ProjectContractResponse?>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
        var contract = await projects.GetContractAsync(request.ProjectId, cancellationToken);
        return AppResponse<ProjectContractResponse?>.Success(contract == null ? null : ProjectContractResponse.From(contract));
    }
}
