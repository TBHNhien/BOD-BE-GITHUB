using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;
using Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CrmAnalyticsEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/crm/analytics")
            .RequireAuthorization()
            .WithTags("CRM Analytics")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/funnel", GetFunnelAsync)
            .RequireAuthorization(Permissions.CrmAnalytics.FunnelRead)
            .WithName("CrmAnalytics.GetFunnel")
            .WithSummary("Get CRM conversion funnel overview and monthly trend")
            .WithDescription("Return Lead to Opportunity to Won funnel counts, conversion rates, pipeline values, open stage breakdown, and 12-month Lead/Opportunity/Won trend.")
            .Produces<AppResponse<CrmFunnelResponse>>(StatusCodes.Status200OK);

        group.MapGet("/status-breakdown", GetStatusBreakdownAsync)
            .RequireAuthorization(Permissions.CrmAnalytics.FunnelRead)
            .WithName("CrmAnalytics.GetStatusBreakdown")
            .WithSummary("Get CRM status breakdown")
            .WithDescription("Count leads by status, opportunities by stage, and customers by status.")
            .Produces<AppResponse<CrmStatusBreakdownResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return endpoint;
    }

    private static async Task<IResult> GetStatusBreakdownAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? industryId = null)
    {
        var response = await mediator.Send(new GetCrmStatusBreakdownQuery
        {
            FromDate = fromDate,
            ToDate = toDate,
            OwnerUserId = ownerUserId,
            IndustryId = industryId
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetFunnelAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] int? year = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? industryId = null)
    {
        var response = await mediator.Send(new GetCrmFunnelQuery
        {
            FromDate = fromDate,
            ToDate = toDate,
            Year = year,
            OwnerUserId = ownerUserId,
            IndustryId = industryId
        }, cancellationToken);

        return response.ToResult(context);
    }
}
