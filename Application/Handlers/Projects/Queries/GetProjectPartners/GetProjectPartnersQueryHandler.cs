using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPartners;

public class GetProjectPartnersQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectPartnersQuery, AppResponse<List<ProjectPartnerResponse>>>
{
    public async Task<AppResponse<List<ProjectPartnerResponse>>> Handle(
        GetProjectPartnersQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<List<ProjectPartnerResponse>>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var partners = await projectRepository.GetProjectPartnersAsync(request.Id, cancellationToken);
        return AppResponse<List<ProjectPartnerResponse>>.Success(partners);
    }
}
