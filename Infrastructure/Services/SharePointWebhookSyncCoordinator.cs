using System.Net;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public sealed class SharePointWebhookSyncCoordinator(
    IServiceScopeFactory scopeFactory,
    IOptions<SharePointSyncConfig> options,
    ILogger<SharePointWebhookSyncCoordinator> logger)
    : BackgroundService, ISharePointWebhookSyncCoordinator
{
    private const int StartupDelaySeconds = 10;
    private const int MaxConflictRetries = 10;

    private readonly object _gate = new();
    private readonly SemaphoreSlim _signal = new(0);
    private bool _syncPending;
    private bool _renewPending;
    private DateTime _syncReadyAtUtc = DateTime.MinValue;
    private int _conflictRetries;

    public void NotifyChange(string? subscriptionId = null, string? resource = null)
    {
        var debounceSeconds = Math.Clamp(options.Value.WebhookDebounceSeconds, 1, 300);

        lock (_gate)
        {
            _syncPending = true;
            _conflictRetries = 0;
            _syncReadyAtUtc = DateTime.UtcNow.AddSeconds(debounceSeconds);
            ReleaseSignalLocked();
        }

        logger.LogInformation(
            "Queued debounced SharePoint webhook sync (subscription={SubscriptionId}, resource={Resource}, debounce={DebounceSeconds}s).",
            subscriptionId ?? "-",
            resource ?? "-",
            debounceSeconds);
    }

    public void NotifyLifecycleEvent(string? lifecycleEvent, string? subscriptionId = null)
    {
        var normalized = lifecycleEvent?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            return;

        logger.LogInformation(
            "Received SharePoint webhook lifecycle event '{LifecycleEvent}' (subscription={SubscriptionId}).",
            normalized,
            subscriptionId ?? "-");

        if (string.Equals(normalized, "missed", StringComparison.OrdinalIgnoreCase))
        {
            NotifyChange(subscriptionId, "lifecycle:missed");
            return;
        }

        if (string.Equals(normalized, "reauthorizationRequired", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "subscriptionRemoved", StringComparison.OrdinalIgnoreCase))
        {
            lock (_gate)
            {
                _renewPending = true;
                ReleaseSignalLocked();
            }
        }
    }

    public void ClearPendingNotifications()
    {
        lock (_gate)
        {
            _syncPending = false;
            _renewPending = false;
            _conflictRetries = 0;
            _syncReadyAtUtc = DateTime.MinValue;
        }

        logger.LogInformation("Cleared pending SharePoint webhook sync and renewal notifications.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Recover any RUNNING sync logs left behind if the server restarted mid-sync.
        try
        {
            using var scope = scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ISharePointDocumentSyncService>();
            await syncService.RecoverOrphanedRunningSyncsAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to recover orphaned RUNNING SharePoint sync logs on startup.");
        }

        // Delay startup subscription bootstrap so Kestrel is already listening for Microsoft Graph validation callbacks.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(StartupDelaySeconds), stoppingToken);
            await EnsureSubscriptionIfEnabledAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to bootstrap SharePoint webhook subscription on startup.");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delay = GetNextWaitDelay(out var shouldRenewNow, out var shouldSyncNow);

                if (shouldRenewNow)
                {
                    await EnsureSubscriptionIfEnabledAsync(stoppingToken);
                    continue;
                }

                if (shouldSyncNow)
                {
                    await ExecuteWebhookSyncAsync(stoppingToken);
                    continue;
                }

                if (delay.HasValue)
                {
                    await _signal.WaitAsync(delay.Value, stoppingToken);
                }
                else
                {
                    await _signal.WaitAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in SharePointWebhookSyncCoordinator loop.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private TimeSpan? GetNextWaitDelay(out bool shouldRenewNow, out bool shouldSyncNow)
    {
        lock (_gate)
        {
            if (_renewPending)
            {
                _renewPending = false;
                shouldRenewNow = true;
                shouldSyncNow = false;
                return null;
            }

            shouldRenewNow = false;

            if (!_syncPending)
            {
                shouldSyncNow = false;
                return null;
            }

            var remaining = _syncReadyAtUtc - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                _syncPending = false;
                shouldSyncNow = true;
                return null;
            }

            shouldSyncNow = false;
            return remaining;
        }
    }

    private async Task EnsureSubscriptionIfEnabledAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<ISharePointDocumentClient>();
        if (!await client.IsWebhookConfiguredAsync(cancellationToken))
            return;

        var info = await client.EnsureWebhookSubscriptionAsync(cancellationToken);
        logger.LogInformation(
            "SharePoint webhook subscription ensured (id={SubscriptionId}, resource={Resource}, expiresUtc={ExpiresUtc}, created={Created}, renewed={Renewed}).",
            info.SubscriptionId,
            info.Resource,
            info.ExpirationDateTimeUtc,
            info.CreatedNew,
            info.Renewed);
    }

    private async Task ExecuteWebhookSyncAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var client = scope.ServiceProvider.GetRequiredService<ISharePointDocumentClient>();
        if (!await client.IsUserEnabledAsync(cancellationToken))
        {
            logger.LogDebug("Skipped pending SharePoint webhook sync because SharePoint sync is disabled by user.");
            return;
        }

        var syncService = scope.ServiceProvider.GetRequiredService<ISharePointDocumentSyncService>();
        var response = await syncService.SyncAsync("WEBHOOK", triggeredByUserId: null, cancellationToken);

        if (response.Result)
        {
            lock (_gate)
            {
                _conflictRetries = 0;
            }

            logger.LogInformation(
                "SharePoint webhook sync succeeded (created={Created}, updated={Updated}, deleted={Deleted}, skipped={Skipped}).",
                response.Data?.DocumentsCreated ?? 0,
                response.Data?.DocumentsUpdated ?? 0,
                response.Data?.DocumentsDeleted ?? 0,
                response.Data?.DocumentsSkipped ?? 0);
            return;
        }

        // Another sync (manual or scheduled) was already running; schedule a follow-up pass so no changes are missed.
        if (response.StatusCode == (int)HttpStatusCode.Conflict)
        {
            var retryDelay = Math.Clamp(options.Value.WebhookDebounceSeconds, 15, 300);
            var requeued = false;
            int attempt;

            lock (_gate)
            {
                attempt = _conflictRetries + 1;
                if (attempt <= MaxConflictRetries)
                {
                    _conflictRetries = attempt;
                    _syncPending = true;
                    _syncReadyAtUtc = DateTime.UtcNow.AddSeconds(retryDelay);
                    requeued = true;
                    ReleaseSignalLocked();
                }
            }

            if (requeued)
            {
                logger.LogInformation(
                    "SharePoint webhook sync deferred because another sync is running (retry {Attempt}/{MaxRetries} in {DelaySeconds}s).",
                    attempt,
                    MaxConflictRetries,
                    retryDelay);
                return;
            }
        }

        logger.LogWarning(
            "SharePoint webhook sync finished with non-success status {StatusCode}: {Message}",
            response.StatusCode,
            response.Message);
    }

    private void ReleaseSignalLocked()
    {
        if (_signal.CurrentCount == 0)
            _signal.Release();
    }
}
