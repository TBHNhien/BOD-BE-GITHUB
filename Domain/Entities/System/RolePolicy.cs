using Domain.Entities.Base;

namespace Domain.Entities.System;

public class RolePolicy : BaseEntity
{
    public ulong RoleId { get; set; }
    public ulong PolicyId { get; set; }
    
    public virtual ApplicationRole? Role { get; set; }
    public virtual Policy? Policy { get; set; }
}