using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectSow;

public class SaveProjectSowCommandHandler(ProjectDossierService service)
    : IRequestHandler<SaveProjectSowCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(SaveProjectSowCommand request, CancellationToken cancellationToken)
    {
        var result = await service.SaveSowAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: request.VersionId == null ? HttpStatusCode.Created : HttpStatusCode.OK);
    }
}
