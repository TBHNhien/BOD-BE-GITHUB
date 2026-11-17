namespace Application.Interfaces.Services;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string url, string? token = null);

    Task<T?> PostAsync<T>(string url, object data,
        string? token = null,
        Dictionary<string, string>? headers = null);
}