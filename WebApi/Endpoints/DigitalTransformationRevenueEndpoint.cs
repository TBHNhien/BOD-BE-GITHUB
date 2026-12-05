using System.Data.Common;
using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Commands.BatchUpsertDigitalTransformationRevenue;
using Application.Handlers.DigitalTransformationRevenues.Commands.CreateDigitalTransformationRevenue;
using Application.Handlers.DigitalTransformationRevenues.Commands.DeleteDigitalTransformationRevenue;
using Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationRevenue;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueDetails;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DigitalTransformationRevenueEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/digital-transformation-revenues")
            .RequireAuthorization()
            .WithTags("Digital Transformation Revenue")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("/summary", GetSummaryAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Read)
            .WithName("DigitalTransformationRevenue.GetSummary")
            .WithSummary("Get revenue grouped by province")
            .WithDescription("Aggregates revenue by province using from/to or year/quarter filters.")
            .Produces<AppResponse<DigitalTransformationRevenueSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("", GetListAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Read)
            .WithName("DigitalTransformationRevenue.GetList")
            .WithSummary("List digital transformation revenues")
            .WithDescription("Filter entries by province, from/to or year/quarter, and keyword.")
            .Produces<AppResponse<List<DigitalTransformationRevenueResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Read)
            .WithName("DigitalTransformationRevenue.GetDetails")
            .WithSummary("Get revenue entry details")
            .Produces<AppResponse<DigitalTransformationRevenueResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Create)
            .WithName("DigitalTransformationRevenue.Create")
            .WithSummary("Create revenue entry")
            .WithDescription("Creates one entry per province and month (YYYY-MM-01).")
            .Accepts<CreateDigitalTransformationRevenueCommand>("application/json")
            .Produces<AppResponse<DigitalTransformationRevenueCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/batch", BatchUpsertAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Update)
            .WithName("DigitalTransformationRevenue.BatchUpsert")
            .WithSummary("Batch upsert revenue entries")
            .WithDescription("Creates, updates, or soft-deletes (when revenue is null) multiple province-month entries in one transaction.")
            .Accepts<BatchUpsertDigitalTransformationRevenueCommand>("application/json")
            .Produces<AppResponse<DigitalTransformationRevenueBatchResultDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Update)
            .WithName("DigitalTransformationRevenue.Update")
            .WithSummary("Update revenue entry")
            .Accepts<UpdateDigitalTransformationRevenueCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.DigitalTransformationRevenue.Delete)
            .WithName("DigitalTransformationRevenue.Delete")
            .WithSummary("Delete revenue entry")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetSummaryAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null)
    {
        var response = await mediator.Send(new GetDigitalTransformationRevenueSummaryQuery
        {
            From = from,
            To = to,
            Year = year,
            Quarter = quarter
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
        [FromQuery] string? q = null)
    {
        var response = await mediator.Send(new GetDigitalTransformationRevenuesQuery
        {
            ProvinceId = provinceId,
            From = from,
            To = to,
            Year = year,
            Quarter = quarter,
            Q = q
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetDigitalTransformationRevenueDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateDigitalTransformationRevenueCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> BatchUpsertAsync(
        [FromBody] BatchUpsertDigitalTransformationRevenueCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateDigitalTransformationRevenueCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteDigitalTransformationRevenueCommand { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               {
                   SqlState: PostgresErrorCodes.UniqueViolation,
                   ConstraintName: "ix_digital_transformation_revenues_province_id_period_start"
               })
        {
            return AppResponse.Fail(
                    "Tỉnh/Thành phố này đã có dữ liệu doanh thu cho tháng đã chọn.",
                    statusCode: HttpStatusCode.Conflict)
                .ToResult(context.HttpContext);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException
                                            or InvalidOperationException { InnerException: DbException })
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<DigitalTransformationRevenueEndpoint>>()
                .LogError(exception, "Digital transformation revenue data access failed.");
            return Results.Problem(
                title: MessageConstants.Http.InternalServerError,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
