using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectAllocations;

public class UpdateProjectAllocationsCommandHandler(ProjectDossierService service)
    : IRequestHandler<UpdateProjectAllocationsCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(UpdateProjectAllocationsCommand request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateAllocationsAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.OK);
    }
}
