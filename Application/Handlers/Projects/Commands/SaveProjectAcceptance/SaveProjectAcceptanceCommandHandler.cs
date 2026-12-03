using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectAcceptance;

public class SaveProjectAcceptanceCommandHandler(ProjectDossierService service)
    : IRequestHandler<SaveProjectAcceptanceCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(SaveProjectAcceptanceCommand request, CancellationToken cancellationToken)
    {
        var result = await service.SaveAcceptanceAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: request.AcceptanceId == null ? HttpStatusCode.Created : HttpStatusCode.OK);
    }
}
