using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogFilters;

public class GetAuditLogFiltersQueryHandler(IAuditLogRepository auditLogRepository)
    : IRequestHandler<GetAuditLogFiltersQuery, AppResponse<AuditLogFilterOptionsResponse>>
{
    public async Task<AppResponse<AuditLogFilterOptionsResponse>> Handle(
        GetAuditLogFiltersQuery request,
        CancellationToken cancellationToken)
    {
        var entityTables = await auditLogRepository.GetDistinctEntityTablesAsync(cancellationToken);

        return AppResponse<AuditLogFilterOptionsResponse>.Success(new AuditLogFilterOptionsResponse
        {
            Actions = AuditLogConstants.Actions.All,
            Categories = AuditLogConstants.Categories.Valid,
            EntityTables = entityTables
        });
    }
}
