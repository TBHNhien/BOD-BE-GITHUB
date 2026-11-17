using Application.Common.Models;
using Application.Interfaces.Services;
using Domain.Enums;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services;

public class RefreshTokenCachingService(IMemoryCache memoryCache) : IRefreshTokenCachingService
{
    private const string CacheKey = "RefreshToken";

    public bool IsValidRefreshToken(string? refreshToken)
    {
        var refreshTokenKey = $"{CacheKey}_{refreshToken}";

        memoryCache.TryGetValue(refreshTokenKey, out RefreshTokenInCaching? refreshTokenInCaching);
        if (refreshTokenInCaching != null) return refreshTokenInCaching.Status == JwtRefreshTokenStatusEnum.Active;

        // If not found the token from the cache, basically, it's still valid :)
        return true;
    }

    public void AddRefreshTokenToCache(string? refreshToken, JwtRefreshTokenStatusEnum status, DateTime expires)
    {
        var refreshTokenKey = $"{CacheKey}_{refreshToken}";
        var cacheEntryOptions = new MemoryCacheEntryOptions { AbsoluteExpiration = expires };
        memoryCache.Set(refreshTokenKey,
            new RefreshTokenInCaching { Status = status, RefreshToken = refreshToken }, cacheEntryOptions);
    }
}