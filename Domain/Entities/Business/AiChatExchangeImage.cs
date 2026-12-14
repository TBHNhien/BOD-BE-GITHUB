using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class AiChatExchangeImage : BaseEntity
{
    public ulong ExchangeId { get; set; }
    public int SortOrder { get; set; }
    public required string FileName { get; set; }
    public required string FilePath { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    public DateTime CreatedAt { get; set; }

    public AiChatExchange Exchange { get; set; } = null!;
}
