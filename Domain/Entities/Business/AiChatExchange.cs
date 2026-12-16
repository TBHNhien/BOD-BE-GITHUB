using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class AiChatExchange : BaseEntity
{
    public ulong UserId { get; set; }
    public string? ExternalThreadId { get; set; }
    public required string Question { get; set; }
    public required string Answer { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<AiChatExchangeImage> Images { get; set; } = new List<AiChatExchangeImage>();
}
