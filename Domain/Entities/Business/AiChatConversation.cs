using Domain.Entities.Base;

namespace Domain.Entities.Business;

/// <summary>One chat of one user. It owns the AI service's thread, which keeps the AI's side of the conversation.</summary>
public class AiChatConversation : BaseEntity
{
    public const int MaxTitleLength = 120;
    private const int GeneratedTitleLength = 80;

    public ulong UserId { get; set; }

    /// <summary>The id clients use, also as the AG-UI threadId. The AI service's own thread id never leaves the server.</summary>
    public Guid PublicId { get; set; }

    public string? ExternalThreadId { get; set; }

    /// <summary>Hash of the instructions the AI thread already holds, so they are sent again only when they change.</summary>
    public string? InstructionsHash { get; set; }

    public required string Title { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastMessageAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<AiChatExchange> Exchanges { get; set; } = new List<AiChatExchange>();

    /// <summary>A title from the first question: one line, cut to a length a list can show.</summary>
    public static string TitleFrom(string? question)
    {
        var text = string.Join(' ', (question ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= GeneratedTitleLength)
            return text;

        // Never cut an emoji in half: a lone surrogate cannot be stored.
        var end = GeneratedTitleLength - 1;
        if (char.IsHighSurrogate(text[end - 1]))
            end--;
        return text[..end].TrimEnd() + "…";
    }
}
