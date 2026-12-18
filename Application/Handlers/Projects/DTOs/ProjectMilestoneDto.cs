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

    public static ProjectMilestoneResponse[] From(ProjectPhase phase)
    {
        var byType = phase.Milestones.ToDictionary(milestone => milestone.Type);
        return Enum.GetValues<ProjectMilestoneType>().Select(type =>
        {
            var milestone = byType.GetValueOrDefault(type);
            return new ProjectMilestoneResponse((int)type, milestone?.PlannedDate, milestone?.ActualDate,
                milestone?.Status ?? NotStarted);
        }).ToArray();
    }
}

public record ProjectMilestonesResponse(ulong PhaseId, long ProjectRevision, int? CurrentMilestone, ProjectMilestoneResponse[] Milestones)
{
    public static ProjectMilestonesResponse From(ProjectPhase phase, long projectRevision)
    {
        var milestones = ProjectMilestoneResponse.From(phase);
        var active = milestones.Where(milestone => milestone.Status == ProjectMilestoneResponse.InProgress).ToArray();
        return new(phase.Id, projectRevision, active.Length == 1 ? active[0].Type : null, milestones);
    }
}
