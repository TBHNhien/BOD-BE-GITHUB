using Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services;

public class AccessTokenBlacklistService : IAccessTokenBlacklistService
{
    private readonly IMemoryCache _cache;

    public AccessTokenBlacklistService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public Task AddAsync(string token, DateTime expiresAt)
    {
        var ttl = expiresAt - DateTime.UtcNow;

        if (ttl <= TimeSpan.Zero)
            return Task.CompletedTask;

        _cache.Set(token, true, ttl);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string token)
    {
        return Task.FromResult(_cache.TryGetValue(token, out _));
    }
}