using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Hr.Commands.SyncHrData;
using Application.Handlers.Hr.DTOs;
using Application.Handlers.Hr.Queries.GetHrSyncLogs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class HrSyncEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/integrations/hr")
            .RequireAuthorization()
            .WithTags("HR Integration")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/sync", TriggerSyncAsync)
            .RequireAuthorization(Permissions.Hr.Sync)
            .WithName("HrSync.Trigger")
            .WithSummary("Trigger HR data sync manually")
            .WithDescription("Synchronize departments (full) and employees (incremental or forced full) from HR System.")
            .Accepts<TriggerHrSyncRequest>("application/json")
            .Produces<AppResponse<HrSyncResultDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapGet("/logs", GetSyncLogsAsync)
            .RequireAuthorization(Permissions.Hr.Read)
            .WithName("HrSync.GetLogs")
            .WithSummary("Get HR sync execution logs")
            .WithDescription("Return paged history of scheduled and manual HR sync executions.")
            .Produces<AppResponse<IPaginate<HrSyncLogResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return endpoint;
    }

    private static async Task<IResult> TriggerSyncAsync(
        [FromBody] TriggerHrSyncRequest? request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new SyncHrDataCommand
        {
            ForceFullSync = request?.ForceFullSync ?? false,
            TriggerSource = "MANUAL"
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetSyncLogsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] HrSyncStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetHrSyncLogsQuery
        {
            Status = status,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return response.ToResult(context);
    }

    public sealed class TriggerHrSyncRequest
    {
        public bool ForceFullSync { get; set; }
    }
}
