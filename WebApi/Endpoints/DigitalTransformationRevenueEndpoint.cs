using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DigitalTransformationRevenueEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/digital-transformation")
            .RequireAuthorization()
            .WithTags("Digital Transformation")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/summary", GetSummaryAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Read)
            .WithName("DigitalTransformation.GetSummary")
            .WithSummary("Get digital transformation revenue grouped by province with monthly P&L trend")
            .WithDescription("Aggregates project revenue, contract value, collected amount, actual cost by province and returns a monthly financialTrend series for the selected period. Passing from=to=YYYY-MM-01 resolves to the full month.")
            .Produces<AppResponse<DigitalTransformationRevenueSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("", GetListAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Read)
            .WithName("DigitalTransformation.GetProjects")
            .WithSummary("List digital transformation projects")
            .WithDescription("Filter digital transformation projects by province, period, currency, and keyword.")
            .Produces<AppResponse<List<DigitalTransformationProjectItemDto>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return endpoint;
    }

    private static async Task<IResult> GetSummaryAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null)
    {
        var response = await mediator.Send(new GetDigitalTransformationRevenueSummaryQuery
        {
            ProvinceId = provinceId,
            From = from,
            To = to,
            Year = year,
            Quarter = quarter,
            AsOfDate = asOfDate,
            Currency = currency
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetListAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null,
        [FromQuery] string? q = null)
    {
        var response = await mediator.Send(new GetDigitalTransformationRevenuesQuery
        {
            ProvinceId = provinceId,
            From = from,
            To = to,
            Year = year,
            Quarter = quarter,
            AsOfDate = asOfDate,
            Currency = currency,
            Q = q
        }, cancellationToken);

        return response.ToResult(context);
    }
}
