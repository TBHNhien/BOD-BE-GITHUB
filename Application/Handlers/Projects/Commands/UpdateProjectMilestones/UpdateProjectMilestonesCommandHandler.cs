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
            foreach (var item in request.Milestones)
            {
                var type = (ProjectMilestoneType)item.Type;
                if (!byType.TryGetValue(type, out var milestone))
                {
                    if (item.PlannedDate == null && item.ActualDate == null)
                        continue;

                    milestone = new ProjectMilestone { ProjectId = project.Id, Type = type };
                    project.Milestones.Add(milestone);
                }

                milestone.PlannedDate = item.PlannedDate;
                milestone.ActualDate = item.ActualDate;
            }

            project.CurrentMilestone = (ProjectMilestoneType?)request.CurrentMilestone;
            return (project.Id, "SAVED", null);
        }, ct);

        var milestones = request.Milestones.OrderBy(item => item.Type)
            .Select(item => ProjectMilestoneResponse.From(item.Type, item.PlannedDate, item.ActualDate, request.CurrentMilestone))
            .ToArray();
        return AppResponse<ProjectMilestonesResponse>.Success(new(result.ProjectRevision, request.CurrentMilestone, milestones));
    }
}
