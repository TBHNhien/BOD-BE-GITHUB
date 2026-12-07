using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Commands.CreateProjectPhase;

public class CreateProjectPhaseCommandHandler(ProjectDossierService service, IProjectRepository projects)
    : IRequestHandler<CreateProjectPhaseCommand, AppResponse<ProjectPhaseResponse>>
{
    public async Task<AppResponse<ProjectPhaseResponse>> Handle(CreateProjectPhaseCommand r, CancellationToken ct)
    {
        var result = await service.SavePhaseAsync(r.ProjectId, null, r, ct);
        var response = (await projects.GetPhaseResponseAsync(r.ProjectId, result.Id, ct))!;
        return AppResponse<ProjectPhaseResponse>.Success(response with { ProjectRevision = result.ProjectRevision, ContractValueCheck = result.Details as ProjectPhaseContractValueCheckResponse },
            statusCode: System.Net.HttpStatusCode.Created);
    }
}
