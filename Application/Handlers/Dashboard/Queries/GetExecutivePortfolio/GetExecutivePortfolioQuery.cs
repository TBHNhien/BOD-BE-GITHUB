using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutivePortfolio;

public class GetExecutivePortfolioQuery : ExecutiveDashboardFilterRequest, IRequest<AppResponse<ExecutivePortfolioResponse>>
{
    public bool? IsDigitalTransformation { get; set; }
}
