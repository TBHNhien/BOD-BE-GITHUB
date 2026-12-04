using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpsertProjectContract;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class UpsertProjectContractCommand : ProjectContractRequest, IRequest<AppResponse<ProjectContractResponse>>
{
    public long ExpectedProjectRevision { get; set; }
    [JsonIgnore]
    public ulong ProjectId { get; set; }
}
