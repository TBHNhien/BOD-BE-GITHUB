using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using MediatR;
namespace Application.Handlers.Projects.Commands.CreateProjectProgressReport;

public class CreateProjectProgressReportCommandHandler(ProjectDossierService service, IProjectDossierRepository repository)
    : IRequestHandler<CreateProjectProgressReportCommand, AppResponse<ProjectProgressReportResponse>>
{
    public async Task<AppResponse<ProjectProgressReportResponse>> Handle(CreateProjectProgressReportCommand r, CancellationToken ct)
    {
        var result = await service.ExecuteAsync(new() { ProjectId = r.Id, ExpectedProjectRevision = r.ExpectedProjectRevision }, async (p, t) =>
        { await service.ApplyProgressAsync(p, r, t); return (p.ProgressHistories.OrderByDescending(x => x.Id).First().Id, "RECORDED", null); }, ct);
        var p = (await repository.LoadAsync(r.Id, false, ct))!;
        return AppResponse<ProjectProgressReportResponse>.Success(ProjectProgressReportResponse.From(p.ProgressHistories.Single(x => x.Id == result.Id)) with { ProjectRevision = result.ProjectRevision });
    }
}
