using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ProjectMilestoneDto(
    [property: JsonRequired, JsonNumberHandling(JsonNumberHandling.Strict)] int Type,
    [property: JsonRequired] DateOnly? PlannedDate,
    [property: JsonRequired] DateOnly? ActualDate);

public record ProjectMilestoneResponse(int Type, DateOnly? PlannedDate, DateOnly? ActualDate, int Status)
{
    private const int NotStarted = 1;
    private const int InProgress = 2;
    private const int Completed = 3;

    public static ProjectMilestoneResponse[] From(Project project)
    {
        var byType = project.Milestones.ToDictionary(milestone => milestone.Type);
        return Enum.GetValues<ProjectMilestoneType>().Select(type =>
        {
            var milestone = byType.GetValueOrDefault(type);
            return From((int)type, milestone?.PlannedDate, milestone?.ActualDate, (int?)project.CurrentMilestone);
        }).ToArray();
    }

    public static ProjectMilestoneResponse From(int type, DateOnly? plannedDate, DateOnly? actualDate, int? currentMilestone)
    {
        var status = NotStarted;
        if (actualDate.HasValue)
            status = Completed;
        else if (type == currentMilestone)
            status = InProgress;

        return new ProjectMilestoneResponse(type, plannedDate, actualDate, status);
    }
}

public record ProjectMilestonesResponse(long ProjectRevision, int? CurrentMilestone, ProjectMilestoneResponse[] Milestones);
