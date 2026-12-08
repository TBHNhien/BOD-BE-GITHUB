using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasPortfolio.DTOs;
using Application.Handlers.SaasPortfolio.Queries.GetSaasPortfolio;
using Application.Handlers.SaasPortfolio.Queries.GetSaasProductOverview;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class SaasPortfolioEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/saas")
            .WithTags("SaaS Portfolio")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/portfolio", GetPortfolioAsync)
            .RequireAuthorization(Permissions.Product.ReadAll)
            .WithName("SaasPortfolio.GetPortfolio")
            .WithSummary("Get SaaS BOD portfolio overview")
            .WithDescription("Return SaaS portfolio KPIs, 12-month revenue trend, customer status summary, and per-product SaaS cards (supporting single-product and combo package allocations).")
            .Produces<AppResponse<SaasPortfolioResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/products/{productId}/overview", GetProductOverviewAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("SaasPortfolio.GetProductOverview")
            .WithSummary("Get SaaS BOD product 360 overview")
            .WithDescription("Return product profile, KPIs, package/industry mix, customer cards, 12-month finance series, and contract summary for a single SaaS product.")
            .Produces<AppResponse<SaasProductOverviewResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetPortfolioAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DashboardPeriodType? periodType = null,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null)
    {
        var response = await mediator.Send(new GetSaasPortfolioQuery
        {
            PeriodType = periodType,
            Year = year,
            Month = month,
            AsOfDate = asOfDate,
            Currency = currency
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetProductOverviewAsync(
        [FromRoute] ulong productId,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DashboardPeriodType? periodType = null,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null)
    {
        var response = await mediator.Send(new GetSaasProductOverviewQuery
        {
            ProductId = productId,
            PeriodType = periodType,
            Year = year,
            Month = month,
            AsOfDate = asOfDate,
            Currency = currency
        }, cancellationToken);

        return response.ToResult(context);
    }
}
