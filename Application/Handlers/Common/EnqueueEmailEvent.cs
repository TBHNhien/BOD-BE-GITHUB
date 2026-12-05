using Application.Common.Constants;
using Application.Common.Models;
using MassTransit;
using MassTransit.DependencyInjection;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Handlers.Common;

public class EnqueueEmailEventRequest : INotification
{
    public required EmailData EmailData { get; set; }
}

public class EnqueueEmailEvent(
    ILogger<EnqueueEmailEvent> logger,
    Bind<IBus, ISendEndpointProvider> sendEndpointProviderBinding
) : INotificationHandler<EnqueueEmailEventRequest>
{
    private readonly ISendEndpointProvider _sendEndpointProvider = sendEndpointProviderBinding.Value;

    public async Task Handle(EnqueueEmailEventRequest notification, CancellationToken cancellationToken)
    {
        try
        {
            var endpoint =
                await _sendEndpointProvider.GetSendEndpoint(new Uri($"queue:{MassTransitConstants.EmailQueueName}"));
            await endpoint.Send(notification.EmailData, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unable to enqueue email.");
        }
    }
}