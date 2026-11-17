using Application.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services;

public class MemoryCachingService(IMemoryCache memoryCache) : IMemoryCachingService
{
    public void SetData<T>(string cacheKey, T value)
    {
        memoryCache.Set(cacheKey, value);
    }

    public T? GetData<T>(string cacheKey)
    {
        memoryCache.TryGetValue(cacheKey, out T? data);
        return data;
    }

    public bool HasKey(string cacheKey)
    {
        return GetData<object>(cacheKey) != null;
    }

    public void ClearData(string cacheKey)
    {
        memoryCache.Remove(cacheKey);
    }
}