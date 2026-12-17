using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectMilestones;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class UpdateProjectMilestonesCommand : IRequest<AppResponse<ProjectMilestonesResponse>>
{
    [JsonIgnore] public ulong ProjectId { get; set; }
    [JsonRequired, JsonNumberHandling(JsonNumberHandling.Strict)] public long ExpectedProjectRevision { get; init; }
    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public int? CurrentMilestone
    {
        get;
        init
        {
            field = value;
            CurrentMilestoneSpecified = true;
        }
    }
    [JsonIgnore] internal bool CurrentMilestoneSpecified { get; private set; }
    [JsonRequired] public ProjectMilestoneDto[] Milestones { get; init; } = [];
}
