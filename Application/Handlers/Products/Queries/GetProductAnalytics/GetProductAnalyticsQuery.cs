using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAnalytics;

public class GetProductAnalyticsQuery : IRequest<AppResponse<ProductAnalyticsResponse>>
{
    public DashboardPeriodType? PeriodType { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public int? Month { get; set; }
    public DateOnly? SpecificDay { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }

    public string? Search { get; set => field = value?.Trim(); }
    public string? Status { get; set => field = value?.Trim(); }
    public string? PricingModel { get; set => field = value?.Trim(); }
    public ulong? OwnerUserId { get; set; }
    public ulong? IndustryId { get; set; }
}
