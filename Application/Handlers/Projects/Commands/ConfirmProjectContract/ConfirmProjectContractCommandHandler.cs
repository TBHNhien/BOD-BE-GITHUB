using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.ConfirmProjectContract;

public class ConfirmProjectContractCommandHandler(ProjectDossierService service)
    : IRequestHandler<ConfirmProjectContractCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(ConfirmProjectContractCommand request, CancellationToken cancellationToken)
    {
        var result = await service.ActOnContractAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.OK);
    }
}
