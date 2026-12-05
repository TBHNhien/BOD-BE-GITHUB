using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Roles.Commands.CreateRole;
using Application.Handlers.Roles.Commands.DeleteRole;
using Application.Handlers.Roles.Commands.UpdateRole;
using Application.Handlers.Roles.Queries.GetPolicies;
using Application.Handlers.Roles.Queries.GetRoleDetails;
using Application.Handlers.Roles.Queries.GetRoles;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class RoleEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/roles")
            .RequireAuthorization()
            .WithTags("Roles");

        group.MapGet("", GetRolesAsync)
            .RequireAuthorization(Permissions.Role.ReadAll)
            .WithName("Role.GetRoles")
            .WithSummary("Get roles")
            .WithDescription("Get paged roles with optional search and active filters.")
            .Produces<AppResponse<IPaginate<GetRolesResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/policy", GetPoliciesAsync)
            .RequireAuthorization(Permissions.Role.ReadAll)
            .WithName("Role.GetPolicies")
            .WithSummary("Get role policies")
            .WithDescription("Get all policies that can be assigned to roles, including Vietnamese/English permission and module names. Ordered by moduleOrder, module, then code.")
            .Produces<AppResponse<List<GetPoliciesResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", GetRoleDetailsAsync)
            .RequireAuthorization(Permissions.Role.Read)
            .WithName("Role.GetDetails")
            .WithSummary("Get role details")
            .WithDescription("Get detailed information for a specific role.")
            .Produces<AppResponse<GetRoleDetailsResponse>>(StatusCodes.Status200OK);

        group.MapPost("", CreateRoleAsync)
            .RequireAuthorization(Permissions.Role.Create)
            .WithName("Role.Create")
            .WithSummary("Create role")
            .WithDescription("The server generates the code from the name (up to 10 characters). Policies are optional.")
            .Accepts<CreateRoleCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}", UpdateRoleAsync)
            .RequireAuthorization(Permissions.Role.Update)
            .WithName("Role.Update")
            .WithSummary("Update role")
            .WithDescription("Update an existing role. Use selectedPolicyIds to replace its policies or send an empty array to clear them. Omit the field or send null to keep the current policies. The Super Administrator role is read-only.")
            .Accepts<UpdateRoleCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id}", DeleteRoleAsync)
            .RequireAuthorization(Permissions.Role.Delete)
            .WithName("Role.Delete")
            .WithSummary("Delete role")
            .WithDescription("Delete a role by id.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> GetRolesAsync(
        IMediator mediator,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetRolesQuery
        {
            Search = search,
            IsActive = isActive,
            Page = page,
            PageSize = pageSize
        });

        return response.ToResult();
    }

    private static async Task<IResult> GetPoliciesAsync(IMediator mediator)
    {
        var response = await mediator.Send(new GetPoliciesQuery());
        return response.ToResult();
    }

    private static async Task<IResult> GetRoleDetailsAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new GetRoleDetailsQuery
        {
            Id = id
        });

        return response.ToResult();
    }

    private static async Task<IResult> CreateRoleAsync([FromBody] CreateRoleCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateRoleAsync([FromRoute] ulong id, [FromBody] UpdateRoleCommand request, IMediator mediator)
    {
        request.Id = id;

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> DeleteRoleAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new DeleteRoleCommand
        {
            Id = id
        });

        return response.ToResult();
    }
}
