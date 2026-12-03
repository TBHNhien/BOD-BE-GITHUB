using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectFinance;

public class UpdateProjectFinanceCommandHandler(ProjectDossierService service)
    : IRequestHandler<UpdateProjectFinanceCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(UpdateProjectFinanceCommand request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateFinanceAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.Created);
    }
}
