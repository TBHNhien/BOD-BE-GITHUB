using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.AcceptProjectPhase;

public class AcceptProjectPhaseCommandHandler(ProjectDossierService service)
    : IRequestHandler<AcceptProjectPhaseCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(AcceptProjectPhaseCommand request, CancellationToken cancellationToken)
    {
        var result = await service.AcceptPhaseAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.OK);
    }
}
