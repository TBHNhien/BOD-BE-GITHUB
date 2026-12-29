using Application.Common.Configs;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class RenewSharePointWebhookJob(
    ISharePointDocumentClient sharePointClient,
    IOptions<SharePointSyncConfig> options,
    ILogger<RenewSharePointWebhookJob> logger
) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var config = options.Value;
        if (!config.Enabled || !config.WebhookEnabled)
        {
            logger.LogDebug("RenewSharePointWebhookJob skipped because SharePointSync webhook is disabled.");
            return;
        }

        if (!await sharePointClient.IsUserEnabledAsync(context.CancellationToken))
        {
            logger.LogDebug("RenewSharePointWebhookJob skipped because SharePoint sync is disabled by user.");
            return;
        }

        if (!await sharePointClient.IsWebhookConfiguredAsync(context.CancellationToken))
        {
            logger.LogWarning("RenewSharePointWebhookJob skipped because SharePointSync webhook configuration is incomplete.");
            return;
        }

        try
        {
            var info = await sharePointClient.EnsureWebhookSubscriptionAsync(context.CancellationToken);
            logger.LogInformation(
                "RenewSharePointWebhookJob ensured subscription {SubscriptionId} (expiresUtc={ExpiresUtc}, created={Created}, renewed={Renewed}).",
                info.SubscriptionId,
                info.ExpirationDateTimeUtc,
                info.CreatedNew,
                info.Renewed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occurred during RenewSharePointWebhookJob execution.");
        }
    }
}
