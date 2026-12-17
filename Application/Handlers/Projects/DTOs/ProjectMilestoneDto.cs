using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ProjectMilestoneDto(
    [property: JsonRequired, JsonNumberHandling(JsonNumberHandling.Strict)] int Type,
    [property: JsonRequired] DateOnly? PlannedDate,
    [property: JsonRequired] DateOnly? ActualDate,
    [property: JsonNumberHandling(JsonNumberHandling.Strict)] int? Status = null);

public record ProjectMilestoneResponse(int Type, DateOnly? PlannedDate, DateOnly? ActualDate, int Status)
{
    internal const int NotStarted = 1;
    internal const int InProgress = 2;
    internal const int Completed = 3;

    public static ProjectMilestoneResponse[] From(Project project)
    {
        var byType = project.Milestones.ToDictionary(milestone => milestone.Type);
        return Enum.GetValues<ProjectMilestoneType>().Select(type =>
        {
            var milestone = byType.GetValueOrDefault(type);
            var status = milestone?.Status ?? LegacyStatus(type, milestone?.ActualDate, project.CurrentMilestone);
            return new ProjectMilestoneResponse((int)type, milestone?.PlannedDate, milestone?.ActualDate, status);
        }).ToArray();
    }

    private static int LegacyStatus(ProjectMilestoneType type, DateOnly? actualDate, ProjectMilestoneType? currentMilestone)
    {
        if (actualDate.HasValue)
            return Completed;
        return type == currentMilestone ? InProgress : NotStarted;
    }
}

public record ProjectMilestonesResponse(long ProjectRevision, int? CurrentMilestone, ProjectMilestoneResponse[] Milestones);
