using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectAddendum;

public class TransitionProjectAddendumCommandHandler(ProjectDossierService service)
    : IRequestHandler<TransitionProjectAddendumCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(TransitionProjectAddendumCommand request, CancellationToken cancellationToken)
    {
        var result = await service.ActOnAddendumAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: request.Operation == ProjectDocumentOperation.REPLACEMENT_DRAFT ? HttpStatusCode.Created : HttpStatusCode.OK);
    }
}
