using System.Text.RegularExpressions;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.UserGroups.Commands.CreateUserGroup;
using Application.Handlers.UserGroups.Commands.DeleteUserGroup;
using Application.Handlers.UserGroups.Commands.UpdateUserGroup;
using Application.Handlers.UserGroups.Queries.GetUserGroupDetails;
using Application.Handlers.UserGroups.Queries.GetUserGroups;
using Application.Handlers.Users.Queries;
using Application.Interfaces.Paginate;
using Domain.Entities.System;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class UserGroupEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/user-groups")
            .RequireAuthorization()
            .WithTags("UserGroups");

        group.MapGet("", GetUserGroupsAsync)
            .RequireAuthorization(Permissions.User.ReadAll)
            .WithName("GetUserGroups")
            .WithSummary("Get user groups")
            .WithDescription("Get paged user groups with optional filters.")
            .Produces<AppResponse<IPaginate<GetUserGroupsResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/datatable", GetDtUserGroupsAsync)
            .RequireAuthorization(Permissions.User.ReadAll)
            .WithName("GetDatatableUserGroups")
            .WithSummary("Get user groups datatable")
            .WithDescription("Get user groups in datatable format for server-side tables.")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id}", GetUserGroupDetailsAsync)
            .RequireAuthorization(Permissions.User.Read)
            .WithName("GetUserGroupDetails")
            .WithSummary("Get user group details")
            .WithDescription("Get detailed information of a specific user group.")
            .Produces<AppResponse<GetUserGroupDetailsResponse>>(StatusCodes.Status200OK);

        group.MapPost("", CreateUserGroupAsync)
            .RequireAuthorization(Permissions.User.Create)
            .WithName("CreateUserGroup")
            .WithSummary("Create user group")
            .WithDescription("Create a new user group.")
            .Accepts<CreateUserGroupCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{id}", UpdateUserGroupAsync)
            .RequireAuthorization(Permissions.User.Update)
            .WithName("UpdateUserGroup")
            .WithSummary("Update user group")
            .WithDescription("Update an existing user group.")
            .Accepts<UpdateUserGroupCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapDelete("/{id}", DeleteUserGroupAsync)
            .RequireAuthorization(Permissions.User.Delete)
            .WithName("DeleteUserGroup")
            .WithSummary("Delete user group")
            .WithDescription("Delete a user group by id.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> GetUserGroupsAsync(HttpContext context, IMediator mediator)
    {
        var request = BuildGetUserGroupsQuery(context.Request.Query);

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetDtUserGroupsAsync(HttpContext context, IMediator mediator)
    {
        var request = BuildDtUserGroupsQuery(context.Request.Query);

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetUserGroupDetailsAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new GetUserGroupDetailsQuery { Id = id });
        return response.ToResult();
    }

    private static async Task<IResult> CreateUserGroupAsync([FromBody] CreateUserGroupCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateUserGroupAsync([FromRoute] ulong id, [FromBody] UpdateUserGroupCommand request, IMediator mediator)
    {
        request.Id = id;

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> DeleteUserGroupAsync([FromRoute] ulong id, IMediator mediator)
    {
        var request = new DeleteUserGroupCommand { Id = id };
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static GetDtUserGroupsQuery BuildDtUserGroupsQuery(IQueryCollection query)
    {
        return new GetDtUserGroupsQuery
        {
            Start = ParseInt(query, "start", 0),
            Length = ParseInt(query, "length", 0),
            Draw = ParseInt(query, "draw", 1),
            Search = ParseSearch(query),
            Order = ParseOrder(query),
            ExcludedUserGroupIds = ParseUlongList(query, "excludedUserGroupIds"),
            IgnoreDisabled = ParseBool(query, "ignoreDisabled", false)
        };
    }

    private static GetUserGroupsQuery BuildGetUserGroupsQuery(IQueryCollection query)
    {
        return new GetUserGroupsQuery
        {
            Keywords = query.TryGetValue("keywords", out var keywords) ? keywords.ToString() : null,
            IsActive = query.TryGetValue("isActive", out var isActive) && bool.TryParse(isActive.ToString(), out var active)
                ? active
                : null,
            UserGroupIds = ParseUlongList(query, "userGroupIds"),
            ExcludedUserGroupIds = ParseUlongList(query, "excludedUserGroupIds"),
            Page = ParseInt(query, "page", 1),
            PageSize = ParseInt(query, "pageSize", AppConstants.DefaultPageSize)
        };
    }

    private static int ParseInt(IQueryCollection query, string key, int fallback)
    {
        return query.TryGetValue(key, out var value) && int.TryParse(value.ToString(), out var parsed)
            ? parsed
            : fallback;
    }

    private static bool ParseBool(IQueryCollection query, string key, bool fallback)
    {
        return query.TryGetValue(key, out var value) && bool.TryParse(value.ToString(), out var parsed)
            ? parsed
            : fallback;
    }

    private static List<ulong> ParseUlongList(IQueryCollection query, string key)
    {
        if (!query.TryGetValue(key, out var values) || values.Count == 0)
            return [];

        var result = new List<ulong>();
        foreach (var raw in values)
        {
            if (raw == null) continue;
            foreach (var item in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (ulong.TryParse(item, out var parsed))
                    result.Add(parsed);
            }
        }

        return result;
    }

    private static Dictionary<string, string> ParseSearch(IQueryCollection query)
    {
        var result = new Dictionary<string, string>();
        if (query.TryGetValue("search[value]", out var value))
            result["value"] = value.ToString();
        if (query.TryGetValue("search[regex]", out var regex))
            result["regex"] = regex.ToString();
        return result;
    }

    private static Dictionary<int, Dictionary<string, string>>? ParseOrder(IQueryCollection query)
    {
        var result = new Dictionary<int, Dictionary<string, string>>();
        var orderRegex = new Regex(@"^order\[(\d+)\]\[(column|dir)\]$", RegexOptions.Compiled);

        foreach (var key in query.Keys)
        {
            var match = orderRegex.Match(key);
            if (!match.Success) continue;

            var index = int.Parse(match.Groups[1].Value);
            var field = match.Groups[2].Value;
            var value = query[key].ToString();

            if (!result.TryGetValue(index, out var order))
            {
                order = new Dictionary<string, string>();
                result[index] = order;
            }

            order[field] = value;
        }

        return result.Count > 0 ? result : null;
    }
}
