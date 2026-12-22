using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class AiChatExchange : BaseEntity
{
    public ulong UserId { get; set; }
    public ulong ConversationId { get; set; }
    public string? ExternalThreadId { get; set; }
    public required string Question { get; set; }
    public required string Answer { get; set; }

    /// <summary>The reply as shown, with its charts and cards. Null for exchanges saved before it was kept.</summary>
    public string? StepsJson { get; set; }

    public DateTime CreatedAt { get; set; }

    public AiChatConversation Conversation { get; set; } = null!;
    public ICollection<AiChatExchangeImage> Images { get; set; } = new List<AiChatExchangeImage>();
}
