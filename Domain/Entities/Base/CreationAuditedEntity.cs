namespace Domain.Entities.Base;

public interface ICreationAuditedEntity : IBaseEntity
{
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
}

[Serializable]
public class CreationAuditedEntity : BaseEntity, ICreationAuditedEntity
{
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
}