using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrSyncLogs;

public class GetHrSyncLogsQuery : IRequest<AppResponse<IPaginate<HrSyncLogResponse>>>
{
    public HrSyncStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
