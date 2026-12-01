using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;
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
            .WithSummary("Get CRM conversion funnel overview")
            .WithDescription("Return Lead to Opportunity to Customer funnel counts, conversion rates, total and weighted pipeline values, and open stage breakdown.")
            .Produces<AppResponse<CrmFunnelResponse>>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> GetFunnelAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? industryId = null)
    {
        var response = await mediator.Send(new GetCrmFunnelQuery
        {
            FromDate = fromDate,
            ToDate = toDate,
            OwnerUserId = ownerUserId,
            IndustryId = industryId
        }, cancellationToken);

        return response.ToResult(context);
    }
}
