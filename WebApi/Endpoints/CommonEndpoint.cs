using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Common;
using MediatR;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CommonEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/common")
            .RequireAuthorization()
            .WithTags("Common");

        group.MapGet("/settings", GetSettingsAsync)
            .WithName("GetCommonSettings")
            .WithSummary("Get common settings")
            .WithDescription("Get the application settings used by the common module.")
            .Produces<AppResponse<GetSettingsResponse>>(StatusCodes.Status200OK);

        group.MapPost("/settings", UpdateSettingsAsync)
            .RequireAuthorization(Permissions.Setting.Update)
            .WithName("UpdateCommonSettings")
            .WithSummary("Update common settings")
            .WithDescription("Update the application settings used by the common module.")
            .Accepts<UpdateSettingsRequest>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/test-response", TestResponseAsync)
            .ExcludeFromDescription()
            .WithName("CommonTestResponse");

        return endpoint;
    }

    private static async Task<IResult> GetSettingsAsync(IMediator mediator)
    {
        var response = await mediator.Send(new GetSettingsRequest());
        return response.ToResult();
    }

    private static async Task<IResult> UpdateSettingsAsync([FromBody] UpdateSettingsRequest request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> TestResponseAsync(
        [FromQuery] int statusCode,
        [FromQuery] string message,
        HttpContext context)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "text/plain";

        var responseFeature = context.Features.Get<IHttpResponseFeature>();
        responseFeature?.ReasonPhrase = message;

        await context.Response.WriteAsync(string.Empty);
        return Results.Empty;
    }
}
