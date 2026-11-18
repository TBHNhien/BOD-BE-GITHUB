using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQuery : PaginationRequest, IRequest<AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public string? Q { get; set => field = value?.Trim(); }
    public string? Status { get; set => field = value?.Trim(); }
    public string? ScheduleStatus { get; set => field = value?.Trim(); }
    public ulong? ManagerUserId { get; set; }
    public ulong? IndustryId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string SortBy { get; set => field = value.Trim().ToLowerInvariant(); } = "updatedat";
    public string SortDir { get; set => field = value.Trim().ToLowerInvariant(); } = "desc";
}
