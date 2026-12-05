using Domain.Enums;

namespace Application.Common.Models;

public class RefreshTokenInCaching
{
    public string? RefreshToken { get; set; }
    public JwtRefreshTokenStatusEnum Status { get; set; }
}