using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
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
            await repository.LoadMilestonesAsync(project, token);
            var byType = project.Milestones.ToDictionary(milestone => milestone.Type);
            var manualStatus = request.Milestones.Any(item => item.Status.HasValue) ||
                project.Milestones.Any(milestone => milestone.Status.HasValue);
            var updates = manualStatus ? ResolveManualUpdates(project, request) : request.Milestones;

            foreach (var item in updates)
            {
                var type = (ProjectMilestoneType)item.Type;
                if (!byType.TryGetValue(type, out var milestone))
                {
                    if (item.Status == null && item.PlannedDate == null && item.ActualDate == null)
                        continue;

                    milestone = new ProjectMilestone { ProjectId = project.Id, Type = type };
                    project.Milestones.Add(milestone);
                }

                milestone.PlannedDate = item.PlannedDate;
                milestone.ActualDate = item.ActualDate;
                milestone.Status = item.Status;
            }

            if (manualStatus)
            {
                var active = updates.Where(item => item.Status == ProjectMilestoneResponse.InProgress).ToArray();
                project.CurrentMilestone = active.Length == 1 ? (ProjectMilestoneType)active[0].Type : null;
            }
            else if (request.CurrentMilestoneSpecified)
            {
                project.CurrentMilestone = (ProjectMilestoneType?)request.CurrentMilestone;
            }

            return (project.Id, "SAVED", ((int?)project.CurrentMilestone, ProjectMilestoneResponse.From(project)));
        }, ct);

        var (current, milestones) = ((int?, ProjectMilestoneResponse[]))result.Details!;
        return AppResponse<ProjectMilestonesResponse>.Success(new(result.ProjectRevision, current, milestones));
    }

    private static ProjectMilestoneDto[] ResolveManualUpdates(Project project, UpdateProjectMilestonesCommand request)
    {
        var requested = request.Milestones.ToDictionary(item => item.Type);
        var currentMilestones = ProjectMilestoneResponse.From(project);
        var completedThrough = currentMilestones
            .Where(current => current.Status != ProjectMilestoneResponse.Completed &&
                requested.GetValueOrDefault(current.Type)?.Status == ProjectMilestoneResponse.Completed)
            .Select(current => current.Type).DefaultIfEmpty().Max();

        return currentMilestones.Select(current =>
        {
            var item = requested.GetValueOrDefault(current.Type) ??
                new ProjectMilestoneDto(current.Type, current.PlannedDate, current.ActualDate);
            var status = current.Type < completedThrough
                ? ProjectMilestoneResponse.Completed
                : item.Status ?? current.Status;
            return item with { Status = status };
        }).ToArray();
    }
}
