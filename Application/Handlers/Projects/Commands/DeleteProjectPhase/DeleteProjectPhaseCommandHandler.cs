using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Commands.DeleteProjectPhase;

public class DeleteProjectPhaseCommandHandler(IProjectRepository projects, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteProjectPhaseCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteProjectPhaseCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var project = await projects.GetForUpdateAsync(request.ProjectId, false, false, ct);
            if (project == null)
                return AppResponse.Fail(MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);
            Application.Common.Helpers.ProjectRevisionGuard.Check(project, request.ExpectedProjectRevision);

            var phase = await projects.GetPhaseAsync(project.Id, request.PhaseId, ct, tracked: true);
            if (phase == null)
                return AppResponse.Fail(MessageConstants.Project.PhaseNotFound, statusCode: HttpStatusCode.NotFound);
            if (phase.Status != ProjectPhaseStatus.PLANNED || phase.ProgressPercent.HasValue && phase.ProgressPercent != 0 ||
                phase.ActualStartDate != null || phase.ActualEndDate != null ||
                phase.ActualAcceptanceDate != null || phase.AcceptedDate != null ||
                phase.ProgressReports.Count > 0 || await projects.HasPhaseFinanceAsync(phase.Id, ct) || await projects.HasPhaseDocumentsAsync(phase.Id, ct))
                return AppResponse.Fail(MessageConstants.Project.PhaseDeleteConflict, statusCode: HttpStatusCode.Conflict);

            projects.RemovePhase(phase);

            project.Revision++;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
