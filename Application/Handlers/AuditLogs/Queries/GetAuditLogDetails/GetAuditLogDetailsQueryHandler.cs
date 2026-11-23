using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogDetails;

public class GetAuditLogDetailsQueryHandler(IAuditLogRepository auditLogRepository)
    : IRequestHandler<GetAuditLogDetailsQuery, AppResponse<AuditLogChangeSetDetailResponse>>
{
    public async Task<AppResponse<AuditLogChangeSetDetailResponse>> Handle(
        GetAuditLogDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var detail = await auditLogRepository.GetChangeSetDetailAsync(request.ChangeSetId, cancellationToken);
        if (detail == null)
            return AppResponse<AuditLogChangeSetDetailResponse>.Fail(
                MessageConstants.Http.NotFound,
                statusCode: HttpStatusCode.NotFound);

        return AppResponse<AuditLogChangeSetDetailResponse>.Success(detail);
    }
}
