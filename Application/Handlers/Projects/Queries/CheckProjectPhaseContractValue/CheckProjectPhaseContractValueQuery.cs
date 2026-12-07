using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
using System.Text.Json.Serialization;
namespace Application.Handlers.Projects.Queries.CheckProjectPhaseContractValue;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class CheckProjectPhaseContractValueQuery : IRequest<AppResponse<ProjectPhaseContractValueCheckResponse>>
{
    [JsonIgnore] public ulong ProjectId { get; set; }
    public ulong? PhaseId { get; set; }
    public decimal? ContractValue { get; set { field = value; ContractValueSpecified = true; } }
    [JsonIgnore] public bool ContractValueSpecified { get; private set; }
}
