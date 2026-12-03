using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectSow;

public class TransitionProjectSowCommandHandler(ProjectDossierService service)
    : IRequestHandler<TransitionProjectSowCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(TransitionProjectSowCommand request, CancellationToken cancellationToken)
    {
        var result = await service.ActOnSowAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.OK);
    }
}
