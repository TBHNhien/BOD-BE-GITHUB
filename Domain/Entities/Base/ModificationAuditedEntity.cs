namespace Domain.Entities.Base;

public interface IModificationAuditedEntity : ICreationAuditedEntity
{
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}

[Serializable]
public class ModificationAuditedEntity : CreationAuditedEntity, IModificationAuditedEntity
{
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}