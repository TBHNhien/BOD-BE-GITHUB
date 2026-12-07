using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectDashboard;

public class GetProjectDashboardQuery : IRequest<AppResponse<ProjectDashboardResponse>>
{
    public string? Q { get; set => field = value?.Trim(); }
    public string? Currency { get; set => field = value?.Trim().ToUpperInvariant(); }
    public DashboardPeriodType? PeriodType { get; set; }
    public bool AllTime { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public int? Month { get; set; }
    public DateOnly? SpecificDay { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public ulong? SalesUserId { get; set; }
    public ulong? IndustryId { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public bool? IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public ulong? ManagerUserId { get; set; }
    public string? FeaturedTab { get; set => field = value?.Trim().ToUpperInvariant(); }
    public int FeaturedLimit { get; set; } = 12;
}
