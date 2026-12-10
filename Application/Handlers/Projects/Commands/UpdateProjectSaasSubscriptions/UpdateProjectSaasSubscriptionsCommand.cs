using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectSaasSubscriptions;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class UpdateProjectSaasSubscriptionsCommand : IRequest<AppResponse<ProjectDossierMutationResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public long? ExpectedProjectRevision { get; set; }
    public ulong[]? SubscriptionIds { get; set; }
}
