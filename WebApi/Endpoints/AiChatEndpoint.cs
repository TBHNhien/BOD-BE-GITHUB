using System.Net;
using System.Text.Json;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.Commands.DeleteAiChatConversation;
using Application.Handlers.AiChat.Commands.RenameAiChatConversation;
using Application.Handlers.AiChat.Commands.SendAiChat;
using Application.Handlers.AiChat.DTOs;
using Application.Handlers.AiChat.Helpers;
using Application.Handlers.AiChat.Queries.GetAiChatConversations;
using Application.Handlers.AiChat.Queries.GetAiChatHistory;
using Application.Handlers.AiChat.Queries.GetAiChatImage;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AiChatEndpoint : IEndpoint
{
    private const int MaxMultipartBytes = AiChatImage.MaxCount * AiChatImage.MaxBytes + 64 * 1024;
    private const long MaxAgUiStreamBodyBytes = 40 * 1024 * 1024;

    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/ai/chat")
            .RequireAuthorization()
            .RequireAuthorization(Permissions.Ai.Chat)
            .WithTags("AI Chat")
            .AddEndpointFilter(async (context, next) =>
            {
                var httpContext = context.HttpContext;
                httpContext.Response.Headers.CacheControl = "no-store";

                // RequireAuthorization trusts the roles in the login token, which can be older than the account.
                var userId = httpContext.RequestServices.GetRequiredService<ICurrentUserService>().UserId;
                var callers = httpContext.RequestServices.GetRequiredService<IMcpCallerResolver>();
                var caller = userId is { } id ? await callers.ResolveAsync(id, httpContext.RequestAborted) : null;
                if (caller is null)
                    return Results.Unauthorized();

                return caller.Has(Permissions.Ai.Chat) ? await next(context) : Results.Forbid();
            });

        group.MapPost("", SendAsync)
            .WithName("AiChat.Send")
            .WithSummary("Send a message to the BOD AI assistant")
            .Produces<AppResponse<AiChatExchangeResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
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
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        group.MapPost("/stream", StreamAgUiAsync)
            .WithMetadata(new RequestSizeLimitAttribute(MaxAgUiStreamBodyBytes))
            .WithName("AiChat.StreamAgUi")
            .WithSummary("Stream AI assistant responses using SSE + AG-UI protocol (CopilotKit compatible, supports frontend GenUI tools and inline PDF/DOCX/PPTX attachments)")
            .WithDescription("Accepts AG-UI RunAgentInput and streams text/event-stream AG-UI events (RUN_STARTED, TEXT_MESSAGE_*, TOOL_CALL_*, RUN_FINISHED, RUN_ERROR). "
                + "threadId is the conversation id (a UUID; an unused one starts a new conversation). Any other value continues the user's latest conversation.")
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/files/{id}", DownloadGeneratedFileAsync)
            .WithName("AiChat.DownloadGeneratedFile")
            .WithSummary("Download a file generated by the AI assistant for the current user")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/conversations", GetConversationsAsync)
            .WithName("AiChat.GetConversations")
            .WithSummary("List the current user's conversations, most recent first")
            .Produces<AppResponse<AiChatConversationListResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPatch("/conversations/{conversationId:guid}", RenameConversationAsync)
            .WithName("AiChat.RenameConversation")
            .WithSummary("Rename one of the current user's conversations")
            .Produces<AppResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/conversations/{conversationId:guid}", DeleteConversationAsync)
            .WithName("AiChat.DeleteConversation")
            .WithSummary("Soft-delete one of the current user's conversations")
            .Produces<AppResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/history", GetHistoryAsync)
            .WithName("AiChat.GetHistory")
            .WithSummary("Get the current user's chat history")
            .WithDescription("Return the newest exchanges first, of one conversation when conversationId is given. Use nextBeforeId as beforeId for older exchanges.")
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
        [FromForm] Guid? conversationId,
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
            ConversationId = conversationId,
            Images = files.Select(file => new AiChatImage(file.OpenReadStream, file.Length, Path.GetFileName(file.FileName))).ToArray()
        }, cancellationToken)).ToResult();
    }

    private static async Task<IResult> GetConversationsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize) =>
        (await mediator.Send(new GetAiChatConversationsQuery
        {
            Page = page,
            PageSize = pageSize
        }, cancellationToken)).ToResult();

    private static async Task<IResult> RenameConversationAsync(
        [FromRoute] Guid conversationId,
        [FromBody] RenameAiChatConversationCommand command,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        command.Id = conversationId;
        return (await mediator.Send(command, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteConversationAsync(
        [FromRoute] Guid conversationId,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteAiChatConversationCommand { Id = conversationId }, cancellationToken)).ToResult();

    private static async Task<IResult> GetHistoryAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] Guid? conversationId = null,
        [FromQuery] ulong? beforeId = null,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize) =>
        (await mediator.Send(new GetAiChatHistoryQuery
        {
            ConversationId = conversationId,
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
        IMcpCallerResolver callers,
        IAiChatClient aiChatClient,
        IAiChatExchangeRepository exchangeRepository,
        IAiChatConversationRepository conversations,
        IEnumerable<IStorageService> storageServices,
        IDateTimeService dateTimeService,
        ILogger<AiChatEndpoint> logger,
        CancellationToken cancellationToken)
    {
        var toolCaller = currentUser.UserId is { } id ? await callers.ResolveAsync(id, cancellationToken) : null;
        if (toolCaller is null)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var userId = toolCaller.UserId;
        var target = await conversations.ResolveAsync(
            userId, Guid.TryParse(input.ThreadId, out var requestedId) ? requestedId : null, cancellationToken);
        var savedTurns = target?.Id is { } storedId
            ? await exchangeRepository.GetLatestTurnsAsync(storedId, AiChatThread.MaxSavedTurns, cancellationToken)
            : [];

        httpContext.Response.StatusCode = StatusCodes.Status200OK;
        httpContext.Response.ContentType = "text/event-stream; charset=utf-8";
        httpContext.Response.Headers.CacheControl = "no-cache, no-store";
        httpContext.Response.Headers.Connection = "keep-alive";
        httpContext.Response.Headers["X-Accel-Buffering"] = "no";

        var recorder = new AiChatStepRecorder();

        async Task EmitEventAsync(AgUiEvent ev, CancellationToken ct)
        {
            recorder.Observe(ev);
            var json = JsonSerializer.Serialize(ev, AgUiJsonOptions);
            await httpContext.Response.WriteAsync($"data: {json}\n\n", ct);
            await httpContext.Response.Body.FlushAsync(ct);
        }

        if (target is null)
        {
            await EmitEventAsync(
                AgUiEvent.RunError(MessageConstants.AiChat.ConversationNotFound, "CONVERSATION_NOT_FOUND"), cancellationToken);
            return;
        }

        var (lastQuestion, lastImages) = ExtractLastUserTurn(input);
        var conversationId = target.Id;
        var isNewTurn = !string.IsNullOrWhiteSpace(lastQuestion) || lastImages.Count > 0;

        // Before the run: an approved email is sent even when the reply that follows fails, and must not look unanswered.
        if (!isNewTurn && conversationId is { } answeredId)
        {
            try
            {
                await exchangeRepository.RecordCardAnswersAsync(answeredId, ExtractToolAnswers(input), CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to store the card answers of user {UserId}", userId);
            }
        }

        async Task<ulong> EnsureConversationAsync() =>
            conversationId ??= await conversations.EnsureAsync(
                userId, target.PublicId, AiChatConversation.TitleFrom(lastQuestion), dateTimeService.UtcNow, CancellationToken.None);

        // Stored as soon as it is known, so a run that is stopped or fails still goes on in the same thread.
        async Task OnThreadIdReceivedAsync(string receivedThreadId, CancellationToken _)
        {
            try
            {
                await conversations.SetExternalThreadAsync(
                    await EnsureConversationAsync(), receivedThreadId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to store the AI chat thread for user {UserId}", userId);
            }
        }

        async Task OnGeneratedFilesDetectedAsync(IReadOnlyList<AiGeneratedFileRef> files, CancellationToken _)
        {
            try
            {
                await exchangeRepository.RecordGeneratedFilesAsync(
                    userId,
                    files.Select(f => (f.AttachmentId, f.FileName)).ToList(),
                    dateTimeService.UtcNow,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to record AI generated files for user {UserId}", userId);
            }
        }

        var result = await aiChatClient.StreamAgUiAsync(
            input,
            toolCaller,
            EmitEventAsync,
            cancellationToken,
            new AiChatThread(target.ExternalThreadId, target.InstructionsHash, savedTurns),
            OnThreadIdReceivedAsync,
            OnGeneratedFilesDetectedAsync);

        if (result.Succeeded)
        {
            var steps = recorder.ToSteps();

            // A turn that only shows a form or an approval is saved without an answer; the reply that follows is added to it.
            if (isNewTurn)
            {
                var now = dateTimeService.UtcNow;
                var storage = storageServices.Single(s => s.StorageType == StorageTypeEnum.AiChatPrivate);
                var uploadedPaths = new List<string>(lastImages.Count);
                var exchangeImages = new List<AiChatExchangeImage>(lastImages.Count);

                try
                {
                    for (var i = 0; i < lastImages.Count; i++)
                    {
                        var img = lastImages[i];
                        var fileName = NormalizeImageFileName(img.FileName, img.ContentType, i + 1);
                        await using var ms = new MemoryStream(img.Bytes, writable: false);
                        var filePath = await storage.UploadFileAsync(ms, fileName, img.ContentType, CancellationToken.None);
                        uploadedPaths.Add(filePath);

                        exchangeImages.Add(new AiChatExchangeImage
                        {
                            SortOrder = i,
                            FileName = fileName,
                            FilePath = filePath,
                            ContentType = img.ContentType,
                            Size = img.Bytes.LongLength,
                            CreatedAt = now
                        });
                    }

                    var question = lastQuestion ?? string.Empty;
                    exchangeRepository.Add(new AiChatExchange
                    {
                        UserId = userId,
                        ConversationId = await EnsureConversationAsync(),
                        ExternalThreadId = result.ExternalThreadId ?? target.ExternalThreadId,
                        Question = question.Length <= 8000 ? question : question[..8000],
                        Answer = result.FinalAssistantText ?? string.Empty,
                        StepsJson = AiChatSteps.ToJson(steps),
                        CreatedAt = now,
                        Images = exchangeImages
                    });
                    await exchangeRepository.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    foreach (var path in uploadedPaths)
                    {
                        try
                        {
                            await storage.DeleteFileAsync(path, CancellationToken.None);
                        }
                        catch (Exception cleanupEx)
                        {
                            logger.LogWarning(cleanupEx, "Failed to cleanup AG-UI chat image {FilePath}", path);
                        }
                    }

                    logger.LogWarning(ex, "Failed to persist AG-UI chat exchange for user {UserId}", userId);
                }
            }
            else if (conversationId is { } continuedId && steps.Count > 0)
            {
                try
                {
                    await exchangeRepository.ContinueLastExchangeAsync(
                        continuedId, result.FinalAssistantText, steps, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to add the AI reply to the last exchange of user {UserId}", userId);
                }
            }

            if (conversationId is { } activeId)
            {
                try
                {
                    await conversations.RecordActivityAsync(
                        activeId, dateTimeService.UtcNow, result.InstructionsHash, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to update the AI conversation of user {UserId}", userId);
                }
            }
        }
    }

    private static async Task<IResult> DownloadGeneratedFileAsync(
        [FromRoute] string id,
        HttpContext httpContext,
        ICurrentUserService currentUser,
        IMcpCallerResolver callers,
        IAiChatExchangeRepository exchangeRepository,
        IAiChatClient aiChatClient,
        CancellationToken cancellationToken)
    {
        var caller = currentUser.UserId is { } userId ? await callers.ResolveAsync(userId, cancellationToken) : null;
        if (caller is null)
            return Results.Unauthorized();

        var normalizedId = id?.Trim() ?? string.Empty;
        if (!caller.IsSuperAdministrator)
        {
            var canAccess = await exchangeRepository.CanUserAccessGeneratedFileAsync(
                caller.UserId, normalizedId, cancellationToken);
            if (!canAccess)
                return Results.NotFound();
        }

        var download = await aiChatClient.DownloadGeneratedFileAsync(normalizedId, cancellationToken);
        if (download.StatusCode != HttpStatusCode.OK || download.Stream is null)
        {
            download.ResponseOwner?.Dispose();
            return download.StatusCode == HttpStatusCode.NotFound
                ? Results.NotFound()
                : Results.Problem(download.ErrorMessage ?? "Unable to download AI file.", statusCode: (int)download.StatusCode);
        }

        if (download.ResponseOwner is not null)
            httpContext.Response.RegisterForDispose(download.ResponseOwner);

        httpContext.Response.Headers.ContentDisposition = download.ContentDisposition ?? "attachment";
        httpContext.Response.Headers.XContentTypeOptions = "nosniff";
        httpContext.Response.Headers.CacheControl = "private, no-store";

        return Results.Stream(download.Stream, download.ContentType ?? "application/octet-stream");
    }

    private sealed record InlineAgUiImage(byte[] Bytes, string ContentType, string? FileName);

    /// <summary>What the dashboard answered for each tool call: the user's choice on a form, an approval or a selection.</summary>
    private static Dictionary<string, string> ExtractToolAnswers(AgUiRunAgentInput input)
    {
        var answers = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var message in input.Messages)
        {
            if (!string.Equals(message.Role, "tool", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(message.ToolCallId) || message.Content is not { } content)
                continue;

            var answer = content.ValueKind == JsonValueKind.String ? content.GetString()! : content.GetRawText();
            answers[message.ToolCallId] = answer.Replace("\0", string.Empty);
        }

        return answers;
    }

    private static (string? Question, List<InlineAgUiImage> Images) ExtractLastUserTurn(AgUiRunAgentInput input)
    {
        var images = new List<InlineAgUiImage>();
        if (input.Messages.Count == 0)
            return (null, images);

        var last = input.Messages[^1];
        if (!string.Equals(last.Role, "user", StringComparison.OrdinalIgnoreCase))
            return (null, images);

        if (last.Content is null || last.Content.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return (null, images);

        if (last.Content.Value.ValueKind == JsonValueKind.String)
            return (last.Content.Value.GetString()?.Trim(), images);

        if (last.Content.Value.ValueKind == JsonValueKind.Array)
        {
            var texts = new List<string>();
            foreach (var part in last.Content.Value.EnumerateArray())
            {
                if (part.ValueKind != JsonValueKind.Object)
                    continue;

                var type = part.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : null;
                if (type == "text" &&
                    part.TryGetProperty("text", out var textProp) &&
                    !string.IsNullOrWhiteSpace(textProp.GetString()))
                {
                    texts.Add(textProp.GetString()!.Trim());
                }
                else if (images.Count < AiChatImage.MaxCount && type == "image_url" &&
                         part.TryGetProperty("image_url", out var imgProp) &&
                         imgProp.ValueKind == JsonValueKind.Object &&
                         imgProp.TryGetProperty("url", out var urlProp) &&
                         TryDecodeBase64Image(urlProp.GetString(), null, out var bytes, out var mime))
                {
                    images.Add(new InlineAgUiImage(bytes, mime, null));
                }
                else if (images.Count < AiChatImage.MaxCount && type == "binary" &&
                         part.TryGetProperty("mimeType", out var mimeProp) &&
                         part.TryGetProperty("data", out var dataProp) &&
                         TryDecodeBase64Image(dataProp.GetString(), mimeProp.GetString(), out var binBytes, out var binMime))
                {
                    var fileName = part.TryGetProperty("filename", out var fnProp) && !string.IsNullOrWhiteSpace(fnProp.GetString())
                        ? fnProp.GetString()!.Trim()
                        : part.TryGetProperty("name", out var nameProp) && !string.IsNullOrWhiteSpace(nameProp.GetString())
                            ? nameProp.GetString()!.Trim()
                            : null;
                    images.Add(new InlineAgUiImage(binBytes, binMime, fileName));
                }
            }

            return (texts.Count > 0 ? string.Join("\n", texts) : null, images);
        }

        return (null, images);
    }

    private static bool TryDecodeBase64Image(
        string? rawData,
        string? explicitMime,
        out byte[] bytes,
        out string normalizedMime)
    {
        bytes = [];
        normalizedMime = string.Empty;
        if (string.IsNullOrWhiteSpace(rawData))
            return false;

        var trimmed = rawData.Trim();
        var mime = explicitMime?.Split(';')[0].Trim().ToLowerInvariant();
        string base64Part;

        if (trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIdx = trimmed.IndexOf(',');
            if (commaIdx <= 5)
                return false;

            var header = trimmed[5..commaIdx];
            if (!header.Contains(";base64", StringComparison.OrdinalIgnoreCase))
                return false;

            var semiIdx = header.IndexOf(';');
            if (semiIdx > 0)
                mime = header[..semiIdx].Trim().ToLowerInvariant();

            base64Part = trimmed[(commaIdx + 1)..];
        }
        else
        {
            base64Part = trimmed;
        }

        if (mime is not ("image/jpeg" or "image/png" or "image/webp"))
            return false;

        try
        {
            var decoded = Convert.FromBase64String(base64Part);
            if (decoded.Length == 0 || decoded.Length > AiChatImage.MaxBytes)
                return false;

            bytes = decoded;
            normalizedMime = mime;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string NormalizeImageFileName(string? rawName, string contentType, int index)
    {
        var name = Path.GetFileName(rawName ?? string.Empty).Replace("\0", string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            var ext = contentType switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => ".bin"
            };
            return $"image-{index}{ext}";
        }

        return name.Length <= 255 ? name : name[..255];
    }
}
