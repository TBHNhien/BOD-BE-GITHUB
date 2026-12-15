using System.Net;
using System.Text.Json;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.Commands.SendAiChat;
using Application.Handlers.AiChat.DTOs;
using Application.Handlers.AiChat.Queries.GetAiChatHistory;
using Application.Handlers.AiChat.Queries.GetAiChatImage;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AiChatEndpoint : IEndpoint
{
    private const int MaxMultipartBytes = AiChatImage.MaxCount * AiChatImage.MaxBytes + 64 * 1024;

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

        group.MapPost("/with-image", SendWithImageAsync)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxMultipartBytes), new RequestFormLimitsAttribute
            {
                MemoryBufferThreshold = MaxMultipartBytes,
                MultipartBodyLengthLimit = MaxMultipartBytes
            })
            .WithName("AiChat.SendWithImage")
            .WithSummary("Send a message with images to the BOD AI assistant")
            .WithDescription($"Send one to {AiChatImage.MaxCount} files, each as a multipart part named image.")
            .Produces<AppResponse<AiChatExchangeResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group.MapPost("/stream", StreamAgUiAsync)
            .WithName("AiChat.StreamAgUi")
            .WithSummary("Stream AI assistant responses using SSE + AG-UI protocol (CopilotKit compatible, supports frontend GenUI tools)")
            .WithDescription("Accepts AG-UI RunAgentInput and streams text/event-stream AG-UI events (RUN_STARTED, TEXT_MESSAGE_*, TOOL_CALL_*, RUN_FINISHED, RUN_ERROR).")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/history", GetHistoryAsync)
            .WithName("AiChat.GetHistory")
            .WithSummary("Get the current user's chat history")
            .WithDescription("Return the newest exchanges first. Use nextBeforeId as beforeId for older exchanges.")
            .Produces<AppResponse<AiChatHistoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{exchangeId}/images/{imageId}", GetImageAsync)
            .WithName("AiChat.GetImage")
            .WithSummary("Stream a private image uploaded in the current user's AI chat history")
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg", additionalContentTypes: ["image/png", "image/webp"])
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> SendAsync(
        [FromBody] SendAiChatCommand command, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(command, cancellationToken)).ToResult();

    private static async Task<IResult> SendWithImageAsync(
        [FromForm] string? message,
        IFormFileCollection files,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (files.Count == 0 || files.Count > AiChatImage.MaxCount ||
            files.Any(file => file.Name != "image" || file.Length == 0))
            return AppResponse<AiChatExchangeResponse>.Fail(
                MessageConstants.AiChat.ImageRequired, statusCode: HttpStatusCode.BadRequest).ToResult();

        if (files.Any(file => file.Length > AiChatImage.MaxBytes))
            return AppResponse<AiChatExchangeResponse>.Fail(
                MessageConstants.AiChat.ImageTooLarge, statusCode: HttpStatusCode.RequestEntityTooLarge).ToResult();

        return (await mediator.Send(new SendAiChatCommand
        {
            Message = message ?? string.Empty,
            Images = files.Select(file => new AiChatImage(file.OpenReadStream, file.Length, Path.GetFileName(file.FileName))).ToArray()
        }, cancellationToken)).ToResult();
    }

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

    private static async Task<IResult> GetImageAsync(
        [FromRoute] ulong exchangeId,
        [FromRoute] ulong imageId,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var image = await mediator.Send(new GetAiChatImageQuery
        {
            ExchangeId = exchangeId,
            ImageId = imageId
        }, cancellationToken);

        return image is null
            ? Results.NotFound()
            : Results.File(image.Stream, image.ContentType, enableRangeProcessing: true);
    }

    private static readonly JsonSerializerOptions AgUiJsonOptions = new(JsonSerializerDefaults.Web);

    private static async Task StreamAgUiAsync(
        HttpContext httpContext,
        [FromBody] AgUiRunAgentInput input,
        ICurrentUserService currentUser,
        IPolicyRepository policyRepository,
        IAiChatClient aiChatClient,
        IAiChatExchangeRepository exchangeRepository,
        IDateTimeService dateTimeService,
        ILogger<AiChatEndpoint> logger,
        CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        httpContext.Response.StatusCode = StatusCodes.Status200OK;
        httpContext.Response.ContentType = "text/event-stream; charset=utf-8";
        httpContext.Response.Headers.CacheControl = "no-cache, no-store";
        httpContext.Response.Headers.Connection = "keep-alive";
        httpContext.Response.Headers["X-Accel-Buffering"] = "no";

        var maxAccessLevel = DocumentAccessHelper.GetUserMaxLevel(currentUser);
        var policies = currentUser.IsSuperAdministrator
            ? new HashSet<string>(StringComparer.Ordinal)
            : (await policyRepository.GetAllPoliciesByUserId(currentUser.UserId.Value)).ToHashSet(StringComparer.Ordinal);

        var toolCaller = new McpCallerPermissions(
            currentUser.UserId.Value,
            currentUser.IsSuperAdministrator,
            maxAccessLevel,
            policies);

        async Task EmitEventAsync(AgUiEvent ev, CancellationToken ct)
        {
            var json = JsonSerializer.Serialize(ev, AgUiJsonOptions);
            await httpContext.Response.WriteAsync($"data: {json}\n\n", ct);
            await httpContext.Response.Body.FlushAsync(ct);
        }

        var result = await aiChatClient.StreamAgUiAsync(input, toolCaller, EmitEventAsync, cancellationToken);

        if (result.Succeeded && !string.IsNullOrWhiteSpace(result.FinalAssistantText))
        {
            var lastQuestion = ExtractLastUserQuestion(input);
            if (!string.IsNullOrWhiteSpace(lastQuestion))
            {
                try
                {
                    exchangeRepository.Add(new AiChatExchange
                    {
                        UserId = currentUser.UserId.Value,
                        Question = lastQuestion.Length <= 8000 ? lastQuestion : lastQuestion[..8000],
                        Answer = result.FinalAssistantText,
                        CreatedAt = dateTimeService.UtcNow
                    });
                    await exchangeRepository.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to persist AG-UI chat exchange for user {UserId}", currentUser.UserId.Value);
                }
            }
        }
    }

    private static string? ExtractLastUserQuestion(AgUiRunAgentInput input)
    {
        if (input.Messages.Count == 0)
            return null;

        var last = input.Messages[^1];
        if (!string.Equals(last.Role, "user", StringComparison.OrdinalIgnoreCase))
            return null;

        if (last.Content is null || last.Content.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        if (last.Content.Value.ValueKind == JsonValueKind.String)
            return last.Content.Value.GetString()?.Trim();

        if (last.Content.Value.ValueKind == JsonValueKind.Array)
        {
            var texts = new List<string>();
            foreach (var part in last.Content.Value.EnumerateArray())
            {
                if (part.ValueKind == JsonValueKind.Object &&
                    part.TryGetProperty("type", out var typeProp) &&
                    typeProp.GetString() == "text" &&
                    part.TryGetProperty("text", out var textProp) &&
                    !string.IsNullOrWhiteSpace(textProp.GetString()))
                {
                    texts.Add(textProp.GetString()!.Trim());
                }
            }
            return texts.Count > 0 ? string.Join("\n", texts) : null;
        }

        return null;
    }
}
