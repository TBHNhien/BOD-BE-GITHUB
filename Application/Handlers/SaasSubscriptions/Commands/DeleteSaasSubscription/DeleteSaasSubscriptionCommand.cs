using Application.Common.Models;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.DeleteSaasSubscription;

public class DeleteSaasSubscriptionCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
