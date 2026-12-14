using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class DocumentSyncLog : BaseEntity
{
    public string TriggerSource { get; set; } = "MANUAL";
    public ulong? TriggeredByUserId { get; set; }
    public DocumentSyncStatus Status { get; set; } = DocumentSyncStatus.RUNNING;
    public int FoldersCreated { get; set; }
    public int FoldersUpdated { get; set; }
    public int FoldersDeleted { get; set; }
    public int DocumentsCreated { get; set; }
    public int DocumentsUpdated { get; set; }
    public int DocumentsSkipped { get; set; }
    public int DocumentsDeleted { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
