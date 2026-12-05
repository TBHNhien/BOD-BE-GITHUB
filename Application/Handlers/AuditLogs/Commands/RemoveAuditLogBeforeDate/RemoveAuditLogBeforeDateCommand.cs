using MediatR;

namespace Application.Handlers.AuditLogs.Commands.RemoveAuditLogBeforeDate;

public class RemoveAuditLogBeforeDateCommand : IRequest<RemoveAuditLogResult>
{
    public DateTime CutoffDate { get; set; }
}

public class RemoveAuditLogResult
{
    public int DeletedCount { get; set; }
}