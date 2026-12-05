using WebApi.Hubs;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;

namespace WebApi.Services;

public class SignalRNotificationSender : INotificationSender
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationSender(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendToUserAsync(ulong userId, object data, CancellationToken ct)
    {
        await _hubContext.Clients.User(userId.ToString())
            .SendAsync("ReceiveNotification", data, ct);
    }
}