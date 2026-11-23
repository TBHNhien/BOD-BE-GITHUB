using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AuditLogs.DTOs;
using Application.Handlers.AuditLogs.Queries.GetAuditLogDetails;
using Application.Handlers.AuditLogs.Queries.GetAuditLogFilters;
using Application.Handlers.AuditLogs.Queries.GetAuditLogs;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AuditLogEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/audits")
            .RequireAuthorization()
            .WithTags("AuditLogs");

        group.MapGet("", GetAuditLogsAsync)
            .RequireAuthorization(Permissions.AuditLog.ReadAll)
            .WithName("AuditLog.GetAuditLogs")
            .WithSummary("Get system audit logs")
            .WithDescription("Get paged audit logs grouped by change set and entity. Supports filtering by search text, category (all/auth/data), actions, entityTables, entityId, fieldName, creatorId, changeSetId, ipAddress, date range and sortDirection (asc/desc). Read-only.")
            .Produces<AppResponse<IPaginate<AuditLogChangeSetResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/filters", GetAuditLogFiltersAsync)
            .RequireAuthorization(Permissions.AuditLog.ReadAll)
            .WithName("AuditLog.GetFilters")
            .WithSummary("Get audit log filter options")
            .WithDescription("Return available actions, categories and distinct entity tables currently recorded in audit logs.")
            .Produces<AppResponse<AuditLogFilterOptionsResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{changeSetId:guid}", GetAuditLogDetailsAsync)
            .RequireAuthorization(Permissions.AuditLog.Read)
            .WithName("AuditLog.GetDetails")
            .WithSummary("Get audit log change set details")
            .WithDescription("Get all entity and field changes recorded under a specific changeSetId.")
            .Produces<AppResponse<AuditLogChangeSetDetailResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static async Task<IResult> GetAuditLogsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? search = null,
        [FromQuery] string? category = null,
        [FromQuery] string[]? actions = null,
        [FromQuery] string[]? entityTables = null,
        [FromQuery] string? entityId = null,
        [FromQuery] string? fieldName = null,
        [FromQuery] ulong? creatorId = null,
        [FromQuery] Guid? changeSetId = null,
        [FromQuery] string? ipAddress = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetAuditLogsQuery
        {
            Search = search,
            Category = category,
            Actions = actions,
            EntityTables = entityTables,
            EntityId = entityId,
            FieldName = fieldName,
            CreatorId = creatorId,
            ChangeSetId = changeSetId,
            IpAddress = ipAddress,
            FromDate = fromDate,
            ToDate = toDate,
            SortDirection = sortDirection,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return response.ToResult();
    }

    private static async Task<IResult> GetAuditLogFiltersAsync(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetAuditLogFiltersQuery(), cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetAuditLogDetailsAsync(
        [FromRoute] Guid changeSetId,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetAuditLogDetailsQuery { ChangeSetId = changeSetId }, cancellationToken);
        return response.ToResult();
    }
}
