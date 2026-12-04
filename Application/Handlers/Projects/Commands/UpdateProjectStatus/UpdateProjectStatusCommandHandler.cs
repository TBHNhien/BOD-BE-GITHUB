using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Domain.Exceptions;
using MediatR;
namespace Application.Handlers.Projects.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommandHandler(ProjectDossierService service) : IRequestHandler<UpdateProjectStatusCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateProjectStatusCommand r, CancellationToken ct)
    {
        await service.ExecuteAsync(new() { ProjectId = r.Id, ExpectedProjectRevision = r.ExpectedProjectRevision, Reason = r.Reason }, async (p, token) =>
        {
            if (p.Status != r.Status && p.Status is "ACCEPTED" or "CANCELLED")
            {
                await service.RequirePermissionAsync(Permissions.Project.DocumentCorrect);
                if (string.IsNullOrWhiteSpace(r.Reason)) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.CorrectionReasonRequired);
            }
            p.Status = r.Status;
            return (p.Id, p.Status, null);
        }, ct);
        return AppResponse.Success();
    }
}
