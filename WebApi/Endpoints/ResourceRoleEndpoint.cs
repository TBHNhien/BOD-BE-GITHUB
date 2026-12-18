using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.ResourceRoles.Commands.CreateResourceRole;
using Application.Handlers.ResourceRoles.Commands.DeleteResourceRole;
using Application.Handlers.ResourceRoles.Commands.UpdateResourceRole;
using Application.Handlers.ResourceRoles.DTOs;
using Application.Handlers.ResourceRoles.Queries.GetResourceRoleDetails;
using Application.Handlers.ResourceRoles.Queries.GetResourceRoles;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class ResourceRoleEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/resource-roles")
            .WithTags("Resource Roles")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetRolesAsync)
            .RequireAuthorization(Permissions.ResourceRole.ReadAll)
            .WithName("ResourceRole.GetRoles")
            .WithSummary("List configured resource roles and default unit costs")
            .WithDescription("Returns all non-deleted resource roles ordered by sortOrder, name and ID. Use isActive=true for project staffing dropdowns.")
            .Produces<AppResponse<List<ResourceRoleResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.ResourceRole.Read)
            .WithName("ResourceRole.GetDetails")
            .WithSummary("Get a resource role configuration by ID")
            .Produces<AppResponse<ResourceRoleResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.ResourceRole.Create)
            .WithName("ResourceRole.Create")
            .WithSummary("Create a resource role with default unit cost")
            .WithDescription("Creates a new resource role. If code is omitted, a unique code is generated from the name.")
            .Produces<AppResponse<ResourceRoleResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.ResourceRole.Update)
            .WithName("ResourceRole.Update")
            .WithSummary("Update a resource role and default unit cost")
            .WithDescription("Updates role metadata and default unit cost. When defaultUnitCost changes, active projects using this role without a custom override automatically recalculate their personnel cost.")
            .Produces<AppResponse<ResourceRoleResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.ResourceRole.Delete)
            .WithName("ResourceRole.Delete")
            .WithSummary("Soft-delete a resource role if not assigned to active projects")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoint;
    }

    private static async Task<IResult> GetRolesAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] string? q = null, [FromQuery] bool? isActive = null) =>
        (await mediator.Send(new GetResourceRolesQuery(q, isActive), cancellationToken)).ToResult();

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetResourceRoleDetailsQuery(id), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateResourceRoleCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.Result
            ? Results.CreatedAtRoute("ResourceRole.GetDetails", new { id = response.Data!.Id }, response)
            : response.ToResult();
    }

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id, [FromBody] UpdateResourceRoleCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteResourceRoleCommand { Id = id }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try { return await next(context); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_resource_roles_code" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
    }
}
