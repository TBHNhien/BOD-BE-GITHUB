using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectAddendum;

public class SaveProjectAddendumCommandHandler(ProjectDossierService service)
    : IRequestHandler<SaveProjectAddendumCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(SaveProjectAddendumCommand request, CancellationToken cancellationToken)
    {
        var result = await service.SaveAddendumAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: request.AddendumId == null ? HttpStatusCode.Created : HttpStatusCode.OK);
    }
}
