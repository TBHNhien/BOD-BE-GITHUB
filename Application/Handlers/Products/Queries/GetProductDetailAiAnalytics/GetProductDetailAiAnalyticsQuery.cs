using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDetailAiAnalytics;

public class GetProductDetailAiAnalyticsQuery : IRequest<AppResponse<ProductDetailAiAnalyticsResponse>>
{
    public ulong ProductId { get; set; }
    public ulong? AiModelId { get; set; }

    public DashboardPeriodType? PeriodType { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public int? Month { get; set; }
    public DateOnly? SpecificDay { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}
