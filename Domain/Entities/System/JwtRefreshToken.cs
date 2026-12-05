using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.System;

public class JwtRefreshToken : BaseEntity
{
    public string? RefreshToken { get; set; }
    public JwtRefreshTokenStatusEnum Status { get; set; } = JwtRefreshTokenStatusEnum.Active;
    public ulong UserId { get; set; }
    public DateTime Expires { get; set; }
}