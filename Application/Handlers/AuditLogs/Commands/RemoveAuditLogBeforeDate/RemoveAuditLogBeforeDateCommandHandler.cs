using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.AuditLogs.Commands.RemoveAuditLogBeforeDate;

public class RemoveAuditLogBeforeDateHandler(
    IAuditLogRepository auditLogRepository
) : IRequestHandler<RemoveAuditLogBeforeDateCommand, RemoveAuditLogResult>
{
    public async Task<RemoveAuditLogResult> Handle(RemoveAuditLogBeforeDateCommand request, CancellationToken cancellationToken)
    {
        var deletedCount = await auditLogRepository.DeleteAsync(
            predicate: x => x.CreatedAt < request.CutoffDate,
            cancellationToken: cancellationToken
        );

        return new RemoveAuditLogResult
        {
            DeletedCount = deletedCount
        };
    }
}