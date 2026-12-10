using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.Commands.SendAiChat;
using Application.Handlers.AiChat.DTOs;
using Application.Handlers.AiChat.Queries.GetAiChatHistory;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AiChatEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/ai/chat")
            .RequireAuthorization()
            .RequireAuthorization(Permissions.Ai.Chat)
            .WithTags("AI Chat")
            .AddEndpointFilter((context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return next(context);
            });

        group.MapPost("", SendAsync)
            .WithName("AiChat.Send")
            .WithSummary("Send a message to the BOD AI assistant")
            .Produces<AppResponse<AiChatExchangeResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group.MapGet("/history", GetHistoryAsync)
            .WithName("AiChat.GetHistory")
            .WithSummary("Get the current user's chat history")
            .WithDescription("Return the newest exchanges first. Use nextBeforeId as beforeId for older exchanges.")
            .Produces<AppResponse<AiChatHistoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static async Task<IResult> SendAsync(
        [FromBody] SendAiChatCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(command, cancellationToken)).ToResult();

    private static async Task<IResult> GetHistoryAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] ulong? beforeId = null,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize) =>
        (await mediator.Send(new GetAiChatHistoryQuery
        {
            BeforeId = beforeId,
            PageSize = pageSize
        }, cancellationToken)).ToResult();
}
