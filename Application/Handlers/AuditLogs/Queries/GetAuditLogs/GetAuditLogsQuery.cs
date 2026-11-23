using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.AuditLogs.Queries.GetAuditLogs;

public class GetAuditLogsQuery : PaginationRequest, IRequest<AppResponse<IPaginate<AuditLogChangeSetResponse>>>
{
    public string? Search { get; set => field = value?.Trim(); }
    public string? Category { get; set => field = value?.Trim(); }
    public string[]? Actions { get; set; }
    public string[]? EntityTables { get; set; }
    public string? EntityId { get; set => field = value?.Trim(); }
    public string? FieldName { get; set => field = value?.Trim(); }
    public ulong? CreatorId { get; set; }
    public Guid? ChangeSetId { get; set; }
    public string? IpAddress { get; set => field = value?.Trim(); }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SortDirection { get; set => field = value?.Trim(); }

    public string[] GetNormalizedActions() => SplitAndNormalize(Actions);
    public string[] GetNormalizedEntityTables() => SplitAndNormalize(EntityTables);

    private static string[] SplitAndNormalize(string[]? rawValues)
    {
        if (rawValues is not { Length: > 0 })
            return [];

        return rawValues
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
