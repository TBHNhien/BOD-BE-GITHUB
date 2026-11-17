using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IRefreshTokenCachingService
{
    public bool IsValidRefreshToken(string? refreshToken);
    public void AddRefreshTokenToCache(string? refreshToken, JwtRefreshTokenStatusEnum status, DateTime expires);
}