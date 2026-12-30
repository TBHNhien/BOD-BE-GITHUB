using Application.Common.Configs;
using Application.Handlers.Documents.Commands.PurgeDeletedDocumentBlobs;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class PurgeDeletedDocumentBlobsJob(
    IMediator mediator,
    IOptions<DocumentCleanupConfig> options,
    ILogger<PurgeDeletedDocumentBlobsJob> logger) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var config = options.Value;
        if (!config.Enabled)
            return;

        var retentionDays = config.RetentionDays > 0 ? config.RetentionDays : 30;
        var batchSize = config.BatchSize > 0 ? config.BatchSize : 100;
        var cutoffUtc = DateTime.UtcNow.AddDays(-retentionDays);

        logger.LogInformation(
            "Starting PurgeDeletedDocumentBlobsJob for documents soft-deleted before {CutoffUtc} (RetentionDays={RetentionDays}, BatchSize={BatchSize})",
            cutoffUtc,
            retentionDays,
            batchSize);

        try
        {
            var result = await mediator.Send(
                new PurgeDeletedDocumentBlobsCommand(cutoffUtc, batchSize),
                context.CancellationToken);

            logger.LogInformation(
                "Finished PurgeDeletedDocumentBlobsJob. Purged CompanyDocuments={CompanyCount}, ProductDocuments={ProductCount}, Failed={FailedCount}",
                result.PurgedCompanyDocuments,
                result.PurgedProductDocuments,
                result.FailedCount);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error occurred during PurgeDeletedDocumentBlobsJob execution at {Time}",
                DateTime.UtcNow);
        }
    }
}
