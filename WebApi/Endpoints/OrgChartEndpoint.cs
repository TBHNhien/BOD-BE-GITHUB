using System.Data.Common;
using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.OrgUnits.Commands.CreateOrgUnit;
using Application.Handlers.OrgUnits.Commands.DeleteOrgUnit;
using Application.Handlers.OrgUnits.Commands.UpdateOrgUnit;
using Application.Handlers.OrgUnits.Commands.UpdateOrgUnitActive;
using Application.Handlers.OrgUnits.Commands.UpdateOrgUnitHeadcount;
using Application.Handlers.OrgUnits.DTOs;
using Application.Handlers.OrgUnits.Queries.GetOrgChart;
using Application.Handlers.OrgUnits.Queries.GetOrgUnitDetails;
using Application.Handlers.OrgUnits.Queries.GetOrgUnits;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class OrgChartEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/org-chart")
            .RequireAuthorization()
            .WithTags("Organization Chart")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetOrgChartAsync)
            .RequireAuthorization(Permissions.OrgUnit.Read)
            .WithName("OrgChart.Get")
            .WithSummary("Get organization chart")
            .WithDescription("Return the hierarchical organization tree.")
            .Produces<AppResponse<List<OrgChartNodeDto>>>(StatusCodes.Status200OK);

        group.MapGet("/units", GetOrgUnitsAsync)
            .RequireAuthorization(Permissions.OrgUnit.Read)
            .WithName("OrgChart.GetUnits")
            .WithSummary("List organization units")
            .WithDescription("Filter units by keyword and active status.")
            .Produces<AppResponse<List<OrgUnitResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/units/{id}", GetOrgUnitDetailsAsync)
            .RequireAuthorization(Permissions.OrgUnit.Read)
            .WithName("OrgChart.GetUnitDetails")
            .WithSummary("Get unit details")
            .Produces<AppResponse<OrgUnitResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/units", CreateOrgUnitAsync)
            .RequireAuthorization(Permissions.OrgUnit.Create)
            .WithName("OrgChart.CreateUnit")
            .WithSummary("Create organization unit")
            .WithDescription("Auto-generates code from name if omitted.")
            .Accepts<CreateOrgUnitCommand>("application/json")
            .Produces<AppResponse<OrgUnitCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/units/{id}", UpdateOrgUnitAsync)
            .RequireAuthorization(Permissions.OrgUnit.Update)
            .WithName("OrgChart.UpdateUnit")
            .WithSummary("Update organization unit")
            .WithDescription("Updates unit fields and parent with cycle validation.")
            .Accepts<UpdateOrgUnitCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/units/{id}/headcount", UpdateOrgUnitHeadcountAsync)
            .RequireAuthorization(Permissions.OrgUnit.Update)
            .WithName("OrgChart.UpdateUnitHeadcount")
            .WithSummary("Update unit headcount")
            .Accepts<UpdateOrgUnitHeadcountCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/units/{id}/active", UpdateOrgUnitActiveAsync)
            .RequireAuthorization(Permissions.OrgUnit.Update)
            .WithName("OrgChart.UpdateUnitActive")
            .WithSummary("Update unit active status")
            .Accepts<UpdateOrgUnitActiveCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/units/{id}", DeleteOrgUnitAsync)
            .RequireAuthorization(Permissions.OrgUnit.Delete)
            .WithName("OrgChart.DeleteUnit")
            .WithSummary("Delete organization unit")
            .WithDescription("Soft-deletes a unit without child units.")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoint;
    }

    private static async Task<IResult> GetOrgChartAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] bool includeInactive = false)
    {
        var response = await mediator.Send(new GetOrgChartQuery
        {
            IncludeInactive = includeInactive
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetOrgUnitsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null)
    {
        var response = await mediator.Send(new GetOrgUnitsQuery
        {
            Q = q,
            IsActive = isActive
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetOrgUnitDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetOrgUnitDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateOrgUnitAsync(
        [FromBody] CreateOrgUnitCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateOrgUnitAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateOrgUnitCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateOrgUnitHeadcountAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateOrgUnitHeadcountCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateOrgUnitActiveAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateOrgUnitActiveCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteOrgUnitAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteOrgUnitCommand { Id = id }, cancellationToken);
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
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_org_units_code" })
        {
            return AppResponse.Fail(L.Get("OrgUnit_CodeDuplicate"), statusCode: HttpStatusCode.Conflict)
                .ToResult(context.HttpContext);
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException
                                            or InvalidOperationException { InnerException: DbException })
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<OrgChartEndpoint>>()
                .LogError(exception, "Organization unit data access failed.");
            return Results.Problem(
                title: MessageConstants.Http.InternalServerError,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
