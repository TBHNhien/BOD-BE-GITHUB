using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.Commands.SendAiChat;
using Application.Handlers.AiChat.DTOs;
using Application.Handlers.AiChat.Queries.GetAiChatHistory;
using Application.Handlers.AiChat.Queries.GetAiChatImage;
using Application.Interfaces.Services;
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
}
