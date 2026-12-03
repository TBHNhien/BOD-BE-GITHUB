using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;

public class UpdateSaasSubscriptionCommand : SaasSubscriptionWriteRequest, IRequest<AppResponse<SaasSubscriptionResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
