using Application.Common.Models;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectResources;

public class UpdateProjectResourcesCommandHandler(ProjectDossierService service)
    : IRequestHandler<UpdateProjectResourcesCommand, AppResponse<object>>
{
    public async Task<AppResponse<object>> Handle(
        UpdateProjectResourcesCommand request, CancellationToken cancellationToken)
    {
        var result = await service.UpdateResourcesAsync(request.ProjectId, request, request.Reason, cancellationToken);
        return AppResponse<object>.Success(result);
    }
}
