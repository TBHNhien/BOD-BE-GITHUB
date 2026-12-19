using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectMilestones;

public class UpdateProjectMilestonesCommandHandler(ProjectDossierService service, IProjectDossierRepository repository)
    : IRequestHandler<UpdateProjectMilestonesCommand, AppResponse<ProjectMilestonesResponse>>
{
    public async Task<AppResponse<ProjectMilestonesResponse>> Handle(UpdateProjectMilestonesCommand request, CancellationToken ct)
    {
        var mutation = new ProjectDossierMutation
        {
            ProjectId = request.ProjectId,
            ExpectedProjectRevision = request.ExpectedProjectRevision
        };
        var result = await service.ExecuteAsync(mutation, async (project, token) =>
        {
            var phase = project.Phases.SingleOrDefault(phase => phase.Id == request.PhaseId && !phase.IsGeneralFinance)
                ?? throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound);
            await repository.LoadMilestonesAsync(phase, token);
            var byType = phase.Milestones.ToDictionary(milestone => milestone.Type);
            var updates = ResolveUpdates(phase, request);

            foreach (var item in updates)
            {
                var type = (ProjectMilestoneType)item.Type;
                if (!byType.TryGetValue(type, out var milestone))
                {
                    if (item.Status == ProjectMilestoneResponse.NotStarted && item.PlannedDate == null && item.ActualDate == null)
                        continue;

                    milestone = new ProjectMilestone { PhaseId = phase.Id, Type = type };
                    phase.Milestones.Add(milestone);
                }

                milestone.PlannedDate = item.PlannedDate;
                milestone.ActualDate = item.ActualDate;
                milestone.Status = item.Status;
            }

            return (project.Id, "SAVED", phase);
        }, ct);

        return AppResponse<ProjectMilestonesResponse>.Success(
            ProjectMilestonesResponse.From((ProjectPhase)result.Details!, result.ProjectRevision));
    }

    private static ProjectMilestoneResponse[] ResolveUpdates(ProjectPhase phase, UpdateProjectMilestonesCommand request)
    {
        var requested = request.Milestones.ToDictionary(item => item.Type);
        var currentMilestones = ProjectMilestoneResponse.From(phase);
        var statusChanges = currentMilestones
            .Select(current => (current.Type, PreviousStatus: current.Status, NewStatus: requested.GetValueOrDefault(current.Type)?.Status))
            .Where(change => change.NewStatus.HasValue && change.NewStatus != change.PreviousStatus)
            .ToArray();
        var resetAfter = statusChanges
            .Where(change => change.NewStatus is ProjectMilestoneResponse.NotStarted or ProjectMilestoneResponse.InProgress)
            .Min(change => (int?)change.Type);

        // Any transition to Completed or InProgress marks all earlier milestones Completed,
        // unless it occurs after an earlier rollback point.
        var completedBefore = statusChanges
            .Where(change => change.NewStatus is ProjectMilestoneResponse.Completed or ProjectMilestoneResponse.InProgress &&
                (!resetAfter.HasValue || change.Type <= resetAfter.Value))
            .Select(change => change.Type).DefaultIfEmpty().Max();

        return currentMilestones.Select(current =>
        {
            var item = requested.GetValueOrDefault(current.Type) ??
                new ProjectMilestoneDto(current.Type, current.PlannedDate, current.ActualDate);
            var status = item.Status ?? current.Status;
            if (resetAfter.HasValue && current.Type > resetAfter.Value)
                status = ProjectMilestoneResponse.NotStarted;
            else if (current.Type < completedBefore)
                status = ProjectMilestoneResponse.Completed;

            return new ProjectMilestoneResponse(item.Type, item.PlannedDate, item.ActualDate, status);
        }).ToArray();
    }
}
