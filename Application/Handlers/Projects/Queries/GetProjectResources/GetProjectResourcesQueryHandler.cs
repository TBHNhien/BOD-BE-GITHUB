using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectResources;

public class GetProjectResourcesQueryHandler(IProjectDossierRepository dossier)
    : IRequestHandler<GetProjectResourcesQuery, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(GetProjectResourcesQuery request, CancellationToken cancellationToken)
    {
        var project = await dossier.LoadAsync(request.ProjectId, false, cancellationToken);
        if (project == null)
            return AppResponse<object>.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        return AppResponse<object>.Success(ProjectDossierReader.Resources(project));
    }
}
