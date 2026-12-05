using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogs;

public class GetAuditLogsQueryHandler(IAuditLogRepository auditLogRepository)
    : IRequestHandler<GetAuditLogsQuery, AppResponse<IPaginate<AuditLogChangeSetResponse>>>
{
    public async Task<AppResponse<IPaginate<AuditLogChangeSetResponse>>> Handle(
        GetAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var canonicalActions = request.GetNormalizedActions()
            .Select(a => AuditLogConstants.Actions.All.FirstOrDefault(
                valid => string.Equals(valid, a, StringComparison.OrdinalIgnoreCase)) ?? a)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var filter = new AuditLogFilterRequest
        {
            Search = request.Search,
            Category = request.Category,
            Actions = canonicalActions,
            EntityTables = request.GetNormalizedEntityTables(),
            EntityId = request.EntityId,
            FieldName = request.FieldName,
            CreatorId = request.CreatorId,
            ChangeSetId = request.ChangeSetId,
            IpAddress = request.IpAddress,
            FromDate = NormalizeUtc(request.FromDate),
            ToDate = NormalizeUtc(request.ToDate),
            SortAscending = string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase),
            Page = request.Page,
            PageSize = request.PageSize
        };

        var result = await auditLogRepository.GetPagedChangeSetsAsync(filter, cancellationToken);
        return AppResponse<IPaginate<AuditLogChangeSetResponse>>.Success(result);
    }

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (!value.HasValue) return null;

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }
}
