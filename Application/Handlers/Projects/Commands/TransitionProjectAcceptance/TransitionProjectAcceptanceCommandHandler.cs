using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectAcceptance;

public class TransitionProjectAcceptanceCommandHandler(ProjectDossierService service)
    : IRequestHandler<TransitionProjectAcceptanceCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(TransitionProjectAcceptanceCommand request, CancellationToken cancellationToken)
    {
        var result = await service.ActOnAcceptanceAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: request.Operation == ProjectDocumentOperation.REPLACEMENT_DRAFT ? HttpStatusCode.Created : HttpStatusCode.OK);
    }
}
