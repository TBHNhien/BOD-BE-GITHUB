using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Handlers.Dashboard.Queries.GetExecutiveHrOverview;
using Application.Handlers.Dashboard.Queries.GetExecutiveOverview;
using Application.Handlers.Dashboard.Queries.GetExecutivePortfolio;
using Application.Handlers.Hr.DTOs;
using MediatR;
using Microsoft.AspNetCore.Http;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DashboardEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/dashboard/executive")
            .WithTags("Dashboard")
            .RequireAuthorization();

        group.MapGet("/overview", GetExecutiveOverviewAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveOverview")
            .WithSummary("Get executive overview")
            .WithDescription("Return financial performance, profit margin, monthly trend, and KPI summary.")
            .Produces<AppResponse<ExecutiveOverviewResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/portfolio", GetExecutivePortfolioAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutivePortfolio")
            .WithSummary("Get executive portfolio")
            .WithDescription("Return project pipeline, SaaS products, and featured partners.")
            .Produces<AppResponse<ExecutivePortfolioResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/hr-overview", GetExecutiveHrOverviewAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveHrOverview")
            .WithSummary("Get executive HR overview and org chart")
            .WithDescription("Return headcount summary, new hires, resignations, department breakdown, and reporting org chart synced from HR System.")
            .Produces<AppResponse<ExecutiveHrOverviewResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static async Task<IResult> GetExecutiveOverviewAsync(
        [AsParameters] GetExecutiveOverviewQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutivePortfolioAsync(
        [AsParameters] GetExecutivePortfolioQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutiveHrOverviewAsync(
        [AsParameters] GetExecutiveHrOverviewQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }
}
