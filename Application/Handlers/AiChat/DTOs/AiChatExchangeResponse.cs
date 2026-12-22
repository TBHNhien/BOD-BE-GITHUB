using Application.Interfaces.Services.AiChat;
using Domain.Entities.Business;

namespace Application.Handlers.AiChat.DTOs;

public record AiChatImageResponse(
    ulong Id,
    string FileName,
    string ContentType,
    long Size,
    int SortOrder,
    string Url);

public record AiChatExchangeResponse(
    ulong Id,
    string Message,
    string Reply,
    DateTime CreatedAt,
    IReadOnlyList<AiChatImageResponse> Images,
    Guid ConversationId,
    IReadOnlyList<AiChatStep>? Steps)
{
    public static AiChatExchangeResponse From(AiChatExchange exchange, Guid conversationId) =>
        new(
            exchange.Id,
            exchange.Question,
            exchange.Answer,
            exchange.CreatedAt,
            exchange.Images
                .OrderBy(image => image.SortOrder)
                .Select(image => new AiChatImageResponse(
                    image.Id,
                    image.FileName,
                    image.ContentType,
                    image.Size,
                    image.SortOrder,
                    $"/api/ai/chat/{exchange.Id}/images/{image.Id}"))
                .ToList(),
            conversationId,
            AiChatSteps.FromJson(exchange.StepsJson));
}
