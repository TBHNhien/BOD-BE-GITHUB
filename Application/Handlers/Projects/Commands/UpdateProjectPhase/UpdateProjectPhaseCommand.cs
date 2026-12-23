using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectPhase;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class UpdateProjectPhaseCommand : ProjectPhaseRequest, IRequest<AppResponse<ProjectPhaseResponse>>
{
    [JsonIgnore]
    public ulong ProjectId { get; set; }

    [JsonIgnore]
    public ulong PhaseId { get; set; }

    // Older clients include the response's payment status when sending the form back.
    [JsonPropertyName("paymentStatus")]
    [JsonIgnore]
    public string? IgnoredPaymentStatus => null;
}
