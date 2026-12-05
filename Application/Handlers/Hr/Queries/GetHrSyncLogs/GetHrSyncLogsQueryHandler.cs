using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrSyncLogs;

public class GetHrSyncLogsQueryHandler(IHrSyncLogRepository hrSyncLogRepository)
    : IRequestHandler<GetHrSyncLogsQuery, AppResponse<IPaginate<HrSyncLogResponse>>>
{
    public async Task<AppResponse<IPaginate<HrSyncLogResponse>>> Handle(
        GetHrSyncLogsQuery request,
        CancellationToken cancellationToken)
    {
        var logs = await hrSyncLogRepository.GetPagingListAsync(
            selector: x => new HrSyncLogResponse
            {
                Id = x.Id,
                ExternalSource = x.ExternalSource,
                SyncType = x.SyncType.ToString(),
                TriggerSource = x.TriggerSource,
                TriggeredByUserId = x.TriggeredByUserId,
                Status = x.Status.ToString(),
                CursorUsedUtc = x.CursorUsedUtc,
                NextCursorUtc = x.NextCursorUtc,
                DepartmentsUpserted = x.DepartmentsUpserted,
                DepartmentsDeactivated = x.DepartmentsDeactivated,
                EmployeesUpserted = x.EmployeesUpserted,
                StartedAt = x.StartedAt,
                CompletedAt = x.CompletedAt,
                ErrorMessage = x.ErrorMessage
            },
            predicate: x => !request.Status.HasValue || x.Status == request.Status.Value,
            orderBy: q => q.OrderByDescending(x => x.StartedAt).ThenByDescending(x => x.Id),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        return AppResponse<IPaginate<HrSyncLogResponse>>.Success(logs);
    }
}
