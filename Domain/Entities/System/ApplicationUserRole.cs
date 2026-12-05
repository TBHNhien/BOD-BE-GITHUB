using Microsoft.AspNetCore.Identity;

namespace Domain.Entities.System;

[Serializable]
public class ApplicationUserRole : IdentityUserRole<ulong>
{
    public virtual ApplicationUser User { get; set; } = new();
    public virtual ApplicationRole Role { get; set; } = new();
}