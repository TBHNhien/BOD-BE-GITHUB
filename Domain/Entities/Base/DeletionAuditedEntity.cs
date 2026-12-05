namespace Domain.Entities.Base;

public interface IDeletionAuditedEntity : IModificationAuditedEntity
{
    public bool IsDeleted { get; }
    public ulong? DeleterId { get; set; }
    public DateTime? DeletedAt { get; set; }
}

[Serializable]
public class DeletionAuditedEntity : ModificationAuditedEntity, IDeletionAuditedEntity
{
    public bool IsDeleted => DeletedAt != null;

    public ulong? DeleterId { get; set; }
    public DateTime? DeletedAt { get; set; }
}