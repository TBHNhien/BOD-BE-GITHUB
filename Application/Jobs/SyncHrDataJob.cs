using Application.Common.Configs;
using Application.Handlers.Hr.Commands.SyncHrData;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class SyncHrDataJob(
    IMediator mediator,
    IOptions<HrSyncConfig> options,
    ILogger<SyncHrDataJob> logger
) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var config = options.Value;
        if (!config.Enabled)
        {
            logger.LogDebug("SyncHrDataJob skipped because HrSyncConfig:Enabled is false.");
            return;
        }

        if (string.IsNullOrWhiteSpace(config.BaseUrl) || string.IsNullOrWhiteSpace(config.ApiKey))
        {
            logger.LogWarning("SyncHrDataJob skipped because HrSyncConfig:BaseUrl or HrSyncConfig:ApiKey is empty.");
            return;
        }

        try
        {
            var response = await mediator.Send(new SyncHrDataCommand
            {
                ForceFullSync = false,
                TriggerSource = "SCHEDULED"
            }, context.CancellationToken);

            if (!response.Result)
            {
                logger.LogWarning("SyncHrDataJob completed with non-success status: {Message}", response.Message);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occurred during SyncHrDataJob execution.");
        }
    }
}
