namespace Application.Interfaces.Services;

public interface INotificationSender
{
    Task SendToUserAsync(ulong userId, object data, CancellationToken ct);
}