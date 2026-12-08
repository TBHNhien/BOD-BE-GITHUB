using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQuery : ProjectFilters, IRequest<AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public string? Status { get; set => field = value?.Trim(); }
    public bool? HasOpportunity { get; set; }
    public decimal? MinContractRevenue { get; set; }
    public decimal? MaxContractRevenue { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
    public string SortBy { get; set => field = value.Trim().ToLowerInvariant(); } = "updatedat";
    public string SortDir { get; set => field = value.Trim().ToLowerInvariant(); } = "desc";
}
