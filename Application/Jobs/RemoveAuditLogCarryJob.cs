using Application.Common.Constants;
using Application.Handlers.AuditLogs.Commands.RemoveAuditLogBeforeDate;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Application.Jobs;

[DisallowConcurrentExecution]
public class RemoveAuditLogCarryJob : IJob
{
    private readonly IMediator _mediator;
    private readonly ILogger<RemoveAuditLogCarryJob> _logger;

    public RemoveAuditLogCarryJob(IMediator mediator, ILogger<RemoveAuditLogCarryJob> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        var cutoffDate = DateTime.UtcNow.AddMonths(-AuditLogConstants.RetentionMonths);

        _logger.LogInformation(
            "Start removing audit logs older than {CutoffDate}", cutoffDate);

        try
        {
            var result = await _mediator.Send(new RemoveAuditLogBeforeDateCommand
            {
                CutoffDate = cutoffDate
            });

            _logger.LogInformation(
                "Finished removing audit logs. Deleted {Count} records before {CutoffDate}",
                result.DeletedCount,
                cutoffDate);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error occurred during RemoveAuditLogCarryJob execution at {Time}",
                DateTime.UtcNow);
        }
    }
}