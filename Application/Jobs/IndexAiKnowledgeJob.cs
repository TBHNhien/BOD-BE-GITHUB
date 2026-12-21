using Application.Interfaces.Services.AiChat;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class IndexAiKnowledgeJob(
    IAiKnowledgeService knowledgeService,
    ILogger<IndexAiKnowledgeJob> logger
) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            await knowledgeService.IndexPendingAsync(context.CancellationToken);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("IndexAiKnowledgeJob was cancelled.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occurred during IndexAiKnowledgeJob execution.");
        }
    }
}
