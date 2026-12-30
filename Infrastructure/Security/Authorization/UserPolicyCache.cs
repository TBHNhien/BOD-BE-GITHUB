using Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Distributed;

namespace Infrastructure.Security.Authorization;

public sealed class UserPolicyCache(IDistributedCache cache) : IUserPolicyCache
{
    public static string KeyFor(ulong userId) => $"user_policies:{userId}";

    public async Task ClearAsync(params IEnumerable<ulong> userIds)
    {
        foreach (var userId in userIds)
            await cache.RemoveAsync(KeyFor(userId));
    }
}
