using Application.Common.Models;
using Application.Handlers.SaasPortfolio.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;

public class GetSaasProductOverviewQuery : IRequest<AppResponse<SaasProductOverviewResponse>>
{
    public ulong ProductId { get; set; }
    public DashboardPeriodType? PeriodType { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public string? Currency { get; set; }
}
