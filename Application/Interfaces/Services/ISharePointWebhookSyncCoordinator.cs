namespace Application.Interfaces.Services;

public interface ISharePointWebhookSyncCoordinator
{
    void NotifyChange(string? subscriptionId = null, string? resource = null);
    void NotifyLifecycleEvent(string? lifecycleEvent, string? subscriptionId = null);
    void ClearPendingNotifications();
}
