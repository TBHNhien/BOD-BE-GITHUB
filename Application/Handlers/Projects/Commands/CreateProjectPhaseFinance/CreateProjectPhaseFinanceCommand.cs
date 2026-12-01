using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.CreateProjectPhaseFinance;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class CreateProjectPhaseFinanceCommand : ProjectPhaseFinanceRequest, IRequest<AppResponse<ProjectPhaseFinanceResponse>>
{
    [JsonIgnore]
    public ulong ProjectId { get; set; }

    [JsonIgnore]
    public ulong PhaseId { get; set; }
}
