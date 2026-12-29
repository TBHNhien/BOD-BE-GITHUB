using Application.Common.Configs;
using Application.Handlers.Documents.Commands.SyncSharePointDocuments;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class SyncSharePointDocumentsJob(
    IMediator mediator,
    ISharePointDocumentClient sharePointClient,
    IOptions<SharePointSyncConfig> options,
    ILogger<SyncSharePointDocumentsJob> logger
) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var config = options.Value;
        if (!config.Enabled)
        {
            logger.LogDebug("SyncSharePointDocumentsJob skipped because SharePointSync:Enabled is false.");
            return;
        }

        if (!await sharePointClient.IsUserEnabledAsync(context.CancellationToken))
        {
            logger.LogDebug("SyncSharePointDocumentsJob skipped because SharePoint sync is disabled by user.");
            return;
        }

        if (!await sharePointClient.IsConfiguredAsync(context.CancellationToken))
        {
            logger.LogWarning("SyncSharePointDocumentsJob skipped because SharePointSync configuration is incomplete.");
            return;
        }

        try
        {
            var response = await mediator.Send(
                new SyncSharePointDocumentsCommand("SCHEDULED"),
                context.CancellationToken);

            if (!response.Result)
            {
                logger.LogWarning(
                    "SyncSharePointDocumentsJob completed with non-success status {StatusCode}: {Message}",
                    response.StatusCode,
                    response.Message);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occurred during SyncSharePointDocumentsJob execution.");
        }
    }
}
