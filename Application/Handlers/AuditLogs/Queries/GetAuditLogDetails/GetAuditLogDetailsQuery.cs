using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogDetails;

public class GetAuditLogDetailsQuery : IRequest<AppResponse<AuditLogChangeSetDetailResponse>>
{
    public Guid ChangeSetId { get; set; }
}
