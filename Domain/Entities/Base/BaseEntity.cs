using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Base;

public interface IBaseEntity
{
    [Key] public ulong Id { get; set; }
}

[Serializable]
public class BaseEntity : IBaseEntity
{
    [Key] public ulong Id { get; set; }
}