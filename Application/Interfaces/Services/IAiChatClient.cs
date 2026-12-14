using System.Net;

namespace Application.Interfaces.Services;

public interface IAiChatClient
{
    Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        string? mcpAccessToken = null);
}

public record AiChatImage(Func<Stream> OpenRead, long Length, string FileName = "")
{
    public const int MaxCount = 5;
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxPixels = 16_000_000;
}

public record AiChatResult(string? Reply, HttpStatusCode StatusCode, IReadOnlyList<string>? ImageContentTypes = null);
