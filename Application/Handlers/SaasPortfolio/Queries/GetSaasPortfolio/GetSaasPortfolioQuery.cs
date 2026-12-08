using Application.Common.Models;
using Application.Handlers.SaasPortfolio.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasPortfolio.Queries.GetSaasPortfolio;

public class GetSaasPortfolioQuery : IRequest<AppResponse<SaasPortfolioResponse>>
{
    public DashboardPeriodType? PeriodType { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public string? Currency { get; set; }
}
