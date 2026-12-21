using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Application.Interfaces.Services.Mcp;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommandHandler(
    ICurrentUserService currentUser,
    IAiChatClient aiChatClient,
    IPolicyRepository policyRepository,
    IAiChatExchangeRepository repository,
    IAiChatConversationRepository conversations,
    IEnumerable<IStorageService> storageServices,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork,
    ILogger<SendAiChatCommandHandler> logger)
    : IRequestHandler<SendAiChatCommand, AppResponse<AiChatExchangeResponse>>
{
    private readonly IStorageService _storage = storageServices.Single(s => s.StorageType == StorageTypeEnum.AiChatPrivate);

    public async Task<AppResponse<AiChatExchangeResponse>> Handle(
        SendAiChatCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse<AiChatExchangeResponse>.Fail(statusCode: HttpStatusCode.Unauthorized);

        var userId = currentUser.UserId.Value;
        var target = await conversations.ResolveAsync(userId, request.ConversationId, cancellationToken);
        if (target is null)
            return AppResponse<AiChatExchangeResponse>.Fail(
                MessageConstants.AiChat.ConversationNotFound, statusCode: HttpStatusCode.NotFound);

        var maxAccessLevel = DocumentAccessHelper.GetUserMaxLevel(currentUser);
        var policies = currentUser.IsSuperAdministrator
            ? new HashSet<string>(StringComparer.Ordinal)
            : (await policyRepository.GetAllPoliciesByUserId(userId)).ToHashSet(StringComparer.Ordinal);

        var toolCaller = new McpCallerPermissions(
            userId,
            currentUser.IsSuperAdministrator,
            maxAccessLevel,
            policies);

        var thread = new AiChatThread(
            target.ExternalThreadId,
            target.InstructionsHash,
            target.Id is { } storedId
                ? await repository.GetLatestTurnsAsync(storedId, AiChatThread.MaxSavedTurns, cancellationToken)
                : []);

        var response = await aiChatClient.SendAsync(
            request.Message, request.Images, cancellationToken, toolCaller, thread);

        if (response.Reply is not { } reply)
        {
            var message = response.StatusCode switch
            {
                HttpStatusCode.ServiceUnavailable => MessageConstants.AiChat.Unavailable,
                HttpStatusCode.GatewayTimeout => MessageConstants.AiChat.Timeout,
                HttpStatusCode.TooManyRequests => MessageConstants.AiChat.RateLimited,
                HttpStatusCode.BadRequest => MessageConstants.AiChat.ImageRequired,
                HttpStatusCode.RequestEntityTooLarge => MessageConstants.AiChat.ImageTooLarge,
                HttpStatusCode.UnsupportedMediaType => MessageConstants.AiChat.InvalidImage,
                _ => MessageConstants.AiChat.Failed
            };

            return AppResponse<AiChatExchangeResponse>.Fail(message, statusCode: response.StatusCode);
        }

        var now = dateTimeService.UtcNow;
        var uploadedPaths = new List<string>(request.Images.Count);
        var exchangeImages = new List<AiChatExchangeImage>(request.Images.Count);

        try
        {
            for (var i = 0; i < request.Images.Count; i++)
            {
                var image = request.Images[i];
                var contentType = response.ImageContentTypes is { Count: > 0 } types && i < types.Count
                    ? types[i]
                    : "application/octet-stream";
                var fileName = NormalizeFileName(image.FileName, contentType, i + 1);

                await using var stream = image.OpenRead();
                var filePath = await _storage.UploadFileAsync(stream, fileName, contentType, cancellationToken);
                uploadedPaths.Add(filePath);

                exchangeImages.Add(new AiChatExchangeImage
                {
                    SortOrder = i,
                    FileName = fileName,
                    FilePath = filePath,
                    ContentType = contentType,
                    Size = image.Length,
                    CreatedAt = now
                });
            }

            var exchange = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var conversationId = await conversations.EnsureAsync(
                    userId, target.PublicId, AiChatConversation.TitleFrom(request.Message), now, ct);

                // A new AI thread holds no instructions yet, so the next streamed turn sends them.
                var instructionsHash = target.InstructionsHash;
                if (response.ExternalThreadId is { } threadId && threadId != target.ExternalThreadId)
                {
                    await conversations.SetExternalThreadAsync(conversationId, threadId, ct);
                    instructionsHash = null;
                }

                var entity = new AiChatExchange
                {
                    UserId = userId,
                    ConversationId = conversationId,
                    ExternalThreadId = response.ExternalThreadId ?? target.ExternalThreadId,
                    Question = request.Message,
                    Answer = reply,
                    CreatedAt = now,
                    Images = exchangeImages
                };

                repository.Add(entity);
                await repository.SaveChangesAsync(ct);
                await conversations.RecordActivityAsync(conversationId, now, instructionsHash, ct);

                if (response.GeneratedFiles is { Count: > 0 } generatedFiles)
                {
                    await repository.RecordGeneratedFilesAsync(
                        userId,
                        generatedFiles.Select(f => (f.AttachmentId, f.FileName)).ToList(),
                        now,
                        ct);
                }

                return entity;
            }, cancellationToken: cancellationToken);

            return AppResponse<AiChatExchangeResponse>.Success(AiChatExchangeResponse.From(exchange, target.PublicId));
        }
        catch
        {
            await TryCleanupUploadedAsync(uploadedPaths);
            throw;
        }
    }

    private async Task TryCleanupUploadedAsync(List<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                await _storage.DeleteFileAsync(path, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to cleanup AI chat image {FilePath}", path);
            }
        }
    }

    private static string NormalizeFileName(string? rawName, string contentType, int index)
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
