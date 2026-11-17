namespace Application.Interfaces.Services;

public interface IMemoryCachingService
{
    public void SetData<T>(string cacheKey, T value);
    public T? GetData<T>(string cacheKey);
    public bool HasKey(string cacheKey);
    public void ClearData(string cacheKey);
}