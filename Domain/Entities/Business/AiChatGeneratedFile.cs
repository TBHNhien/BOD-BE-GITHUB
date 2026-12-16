using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class AiChatGeneratedFile : BaseEntity
{
    public ulong UserId { get; set; }
    public required string AttachmentId { get; set; }
    public string? FileName { get; set; }
    public DateTime CreatedAt { get; set; }
}
