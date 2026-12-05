namespace Application.Interfaces.Services;

/// <summary>
/// Information about the client that sent the current request. Values are null outside an HTTP request.
/// </summary>
public interface IClientInfoService
{
    string? IpAddress { get; }
    string? UserAgent { get; }
}
