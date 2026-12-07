using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Commands.UpdateProjectPhase;

public class UpdateProjectPhaseCommandHandler(ProjectDossierService service, IProjectRepository projects)
    : IRequestHandler<UpdateProjectPhaseCommand, AppResponse<ProjectPhaseResponse>>
{
    public async Task<AppResponse<ProjectPhaseResponse>> Handle(UpdateProjectPhaseCommand r, CancellationToken ct)
    {
        var result = await service.SavePhaseAsync(r.ProjectId, r.PhaseId, r, ct);
        var response = (await projects.GetPhaseResponseAsync(r.ProjectId, result.Id, ct))!;
        return AppResponse<ProjectPhaseResponse>.Success(response with { ProjectRevision = result.ProjectRevision, ContractValueCheck = result.Details as ProjectPhaseContractValueCheckResponse },
            statusCode: System.Net.HttpStatusCode.OK);
    }
}
