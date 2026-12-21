using Domain.Entities.Business;

namespace Application.Handlers.AiChat.DTOs;

public record AiChatConversationResponse(Guid Id, string Title, DateTime CreatedAt, DateTime LastMessageAt)
{
    public static AiChatConversationResponse From(AiChatConversation conversation) =>
        new(conversation.PublicId, conversation.Title, conversation.CreatedAt, conversation.LastMessageAt);
}
