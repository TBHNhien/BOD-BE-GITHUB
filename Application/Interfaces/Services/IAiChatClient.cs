using System.Net;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;

namespace Application.Interfaces.Services;

public interface IAiChatClient
{
    Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        McpCallerPermissions? toolCaller = null,
        IReadOnlyList<AiChatHistoryTurn>? history = null);

    Task<AgUiStreamResult> StreamAgUiAsync(
        AgUiRunAgentInput input,
        McpCallerPermissions toolCaller,
        Func<AgUiEvent, CancellationToken, Task> emitEventAsync,
        CancellationToken cancellationToken);
}

public record AiChatHistoryTurn(string Question, string Answer, int ImageCount = 0);

public record AiChatImage(Func<Stream> OpenRead, long Length, string FileName = "")
{
    public const int MaxCount = 5;
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxPixels = 16_000_000;
}

public record AiChatResult(string? Reply, HttpStatusCode StatusCode, IReadOnlyList<string>? ImageContentTypes = null);
