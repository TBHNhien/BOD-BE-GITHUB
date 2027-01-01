using System.Text.RegularExpressions;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Users.Commands.ChangePassword;
using Application.Handlers.Users.Commands.CreateUserCommand;
using Application.Handlers.Users.Commands.DeleteUsers;
using Application.Handlers.Users.Commands.ResetUserPassword;
using Application.Handlers.Users.Commands.UpdateCurrentUserProfile;
using Application.Handlers.Users.Commands.UpdateUserAiPermissions;
using Application.Handlers.Users.Commands.UpdateUserCommand;
using Application.Handlers.Users.DTOs;
using Application.Handlers.Users.Queries;
using Application.Handlers.Users.Queries.GetUserAiPermissions;
using Application.Interfaces.Paginate;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class UserEndpoint : IEndpoint
{
    private const string EmployeeLifecycleDeprecationNote =
        "Deprecated for employee lifecycle management. Employee accounts must be managed via `/admin/employees`.";

    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/users")
            .RequireAuthorization()
            .WithTags("Users");

        group.MapGet("", GetUsersAsync)
            .RequireAuthorization(Permissions.User.ReadAll)
            .WithName("GetUsers")
            .WithSummary("Get users")
            .WithDescription("Get paged users with optional filters.")
            .Produces<AppResponse<IPaginate<UserReponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/datatable", GetDtUsersAsync)
            .RequireAuthorization(Permissions.User.ReadAll)
            .WithName("GetDatatableUsers")
            .WithSummary("Get users datatable")
            .WithDescription("Get users in datatable format for server-side tables.")
            .Produces<AppResponse<DatatablesResponse<UserInfo>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id}", GetUserDetailsAsync)
            .RequireAuthorization(Permissions.User.Read)
            .WithName("GetUserDetails")
            .WithSummary("Get user details")
            .WithDescription($"Get detailed information of a specific user. {EmployeeLifecycleDeprecationNote}")
            .WithOpenApi(DeprecateEmployeeLifecycleOperation)
            .Produces<AppResponse<UserDetailResponse>>(StatusCodes.Status200OK);

        group.MapDelete("/{id}", DeleteUserAsync)
            .RequireAuthorization(Permissions.User.Delete)
            .WithName("DeleteUser")
            .WithSummary("Delete user")
            .WithDescription($"Deactivate and delete a user by id. {EmployeeLifecycleDeprecationNote}")
            .WithOpenApi(DeprecateEmployeeLifecycleOperation)
            .Produces<AppResponse>(StatusCodes.Status200OK);

        group.MapPost("", CreateUserAsync)
            .RequireAuthorization(Permissions.User.Create)
            .WithName("CreateUser")
            .WithSummary("Create user")
            .WithDescription($"Create a new user. The optional salutation field accepts Anh, Chi, Ong or Ba. {EmployeeLifecycleDeprecationNote}")
            .WithOpenApi(DeprecateEmployeeLifecycleOperation)
            .Accepts<CreateUserCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPatch("/{id}", UpdateUserAsync)
            .RequireAuthorization(Permissions.User.Update)
            .WithName("UpdateUser")
            .WithSummary("Update user")
            .WithDescription($"Update an existing user. The optional salutation field accepts Anh, Chi, Ong or Ba. {EmployeeLifecycleDeprecationNote}")
            .WithOpenApi(DeprecateEmployeeLifecycleOperation)
            .Accepts<UpdateUserCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/{id}/reset-password", ResetUserPasswordAsync)
            .RequireAuthorization(Permissions.User.Update)
            .WithName("ResetUserPassword")
            .WithSummary("Reset a user's password to the system default")
            .WithDescription("Sets the default password, revokes the user's sessions and returns the default password in data.")
            .Produces<AppResponse<string>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/ai-permissions", GetUserAiPermissionsAsync)
            .RequireAuthorization($"{Permissions.User.Read}|{Permissions.User.Update}")
            .WithName("GetUserAiPermissions")
            .WithSummary("Get AI document and tool permissions configured for a specific user")
            .WithDescription("Returns all configurable user-level AI permissions (document reading and email sending) together with their assignment status for the target user.")
            .Produces<AppResponse<UserAiPermissionsResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/ai-permissions", UpdateUserAiPermissionsAsync)
            .RequireAuthorization(Permissions.User.Update)
            .WithName("UpdateUserAiPermissions")
            .WithSummary("Update AI document and tool permissions for a specific user")
            .WithDescription("Replaces the user-level AI permissions (document reading and email sending) assigned to the target user.")
            .Accepts<UpdateUserAiPermissionsCommand>("application/json")
            .Produces<AppResponse<UserAiPermissionsResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/avatar", async (ulong id, IFormFile file, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.UploadUserAvatarAsync(id, file, ct)).ToResult())
            .RequireAuthorization(Permissions.User.Update)
            .DisableAntiforgery()
            .WithName("UploadUserAvatar")
            .WithSummary("Upload or replace a user's avatar image (PNG/JPG/WEBP/GIF, max 5MB)")
            .Produces<AppResponse<EntityLogoUploadResult>>(StatusCodes.Status200OK);

        group.MapDelete("/{id}/avatar", async (ulong id, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.DeleteUserAvatarAsync(id, ct)).ToResult())
            .RequireAuthorization(Permissions.User.Update)
            .WithName("DeleteUserAvatar")
            .WithSummary("Remove the avatar of a user")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        // Chỉ cần đăng nhập: người xem danh sách CRM thường không có quyền User.Read.
        group.MapGet("/{id}/avatar", async (ulong id, IEntityLogoService logoService, HttpContext httpContext, CancellationToken ct) =>
        {
            var file = await logoService.GetUserAvatarStreamAsync(id, ct);
            if (file == null) return Results.NotFound();
            httpContext.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
        })
            .WithName("GetUserAvatar")
            .WithSummary("Stream the avatar image of a user");

        group.MapPatch("/me", UpdateCurrentUserAsync)
            .WithName("UpdateCurrentUser")
            .WithSummary("Update current user")
            .WithDescription("Update the current authenticated user's profile. The optional salutation field accepts Anh, Chi, Ong or Ba.")
            .Accepts<UpdateCurrentUserProfileCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/me/change-password", ChangePasswordAsync)
            .WithName("ChangeCurrentUserPassword")
            .WithSummary("Change current user password")
            .WithDescription("Change the current authenticated user's password and revoke the refresh token.")
            .Accepts<ChangePasswordCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return endpoint;
    }

    private static async Task<IResult> GetUsersAsync(
        IMediator mediator,
        [FromQuery] string? searchTerm = null,
        [FromQuery] ulong? roleId = null,
        [FromQuery] bool? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var request = new GetUsersQuery
        {
            SearchTerm = searchTerm,
            RoleId = roleId,
            Status = status,
            Page = page,
            PageSize = pageSize
        };

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetDtUsersAsync(HttpContext context, IMediator mediator)
    {
        var request = BuildDtUsersQuery(context.Request.Query);

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetUserDetailsAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new GetUserDetailsQuery { Id = id });
        return response.ToResult();
    }

    private static async Task<IResult> DeleteUserAsync([FromRoute] ulong id, IMediator mediator)
    {
        var request = new DeleteUsersCommand { DeleteId = id };
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> CreateUserAsync([FromBody] CreateUserCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateUserAsync([FromRoute] ulong id, [FromBody] UpdateUserCommand request, IMediator mediator)
    {
        request.Id = id;

        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> ResetUserPasswordAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new ResetUserPasswordCommand(id), cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetUserAiPermissionsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetUserAiPermissionsQuery(id), cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateUserAiPermissionsAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateUserAiPermissionsCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.UserId = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateCurrentUserAsync([FromBody] UpdateCurrentUserProfileCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> ChangePasswordAsync([FromBody] ChangePasswordCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static GetDtUsersQuery BuildDtUsersQuery(IQueryCollection query)
    {
        return new GetDtUsersQuery
        {
            Start = ParseInt(query, "start", 0),
            Length = ParseInt(query, "length", 0),
            Draw = ParseInt(query, "draw", 1),
            Search = ParseSearch(query),
            Order = ParseOrder(query),
            ExcludedUserIds = ParseUlongList(query, "excludedUserIds"),
            IgnoreDisabled = ParseBool(query, "ignoreDisabled", false)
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

    private static OpenApiOperation DeprecateEmployeeLifecycleOperation(OpenApiOperation operation)
    {
        operation.Deprecated = true;
        return operation;
    }
}
