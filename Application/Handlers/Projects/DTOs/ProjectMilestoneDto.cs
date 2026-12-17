using System.Text.Json.Serialization;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record ProjectMilestoneDto(
    [property: JsonRequired, JsonNumberHandling(JsonNumberHandling.Strict)] int Type,
    [property: JsonRequired] DateOnly? PlannedDate,
    [property: JsonRequired] DateOnly? ActualDate)
{
    public static ProjectMilestoneDto[] From(Project project)
    {
        var byType = project.Milestones.ToDictionary(milestone => milestone.Type);
        return Enum.GetValues<ProjectMilestoneType>().Select(type =>
        {
            var milestone = byType.GetValueOrDefault(type);
            return new ProjectMilestoneDto((int)type, milestone?.PlannedDate, milestone?.ActualDate);
        }).ToArray();
    }
}

public record ProjectMilestonesResponse(long ProjectRevision, int? CurrentMilestone, ProjectMilestoneDto[] Milestones);
