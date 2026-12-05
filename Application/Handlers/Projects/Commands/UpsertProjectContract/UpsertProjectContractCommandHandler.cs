using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Commands.UpsertProjectContract;

public class UpsertProjectContractCommandHandler(ProjectDossierService service, IProjectRepository projects)
    : IRequestHandler<UpsertProjectContractCommand, AppResponse<ProjectContractResponse>>
{
    public async Task<AppResponse<ProjectContractResponse>> Handle(UpsertProjectContractCommand r, CancellationToken ct)
    {
        var result = await service.ExecuteAsync(new() { ProjectId = r.ProjectId, ExpectedProjectRevision = r.ExpectedProjectRevision, Reason = r.Reason }, async (p, token) =>
        { await service.ApplyContractAsync(p, r, token); return (p.Id, "SAVED", null); }, ct);
        var c = (await projects.GetContractAsync(r.ProjectId, ct))!;
        return AppResponse<ProjectContractResponse>.Success(ProjectContractResponse.From(c) with { ProjectRevision = result.ProjectRevision });
    }
}
