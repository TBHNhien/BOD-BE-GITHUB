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
        AiChatThread? thread = null);

    Task<AgUiStreamResult> StreamAgUiAsync(
        AgUiRunAgentInput input,
        McpCallerPermissions toolCaller,
        Func<AgUiEvent, CancellationToken, Task> emitEventAsync,
        CancellationToken cancellationToken,
        AiChatThread? thread = null,
        Func<string, CancellationToken, Task>? onThreadIdReceived = null,
        Func<IReadOnlyList<AiGeneratedFileRef>, CancellationToken, Task>? onGeneratedFilesDetected = null);

    Task<AiGeneratedFileDownload> DownloadGeneratedFileAsync(
        string attachmentId,
        CancellationToken cancellationToken);
}

public record AiChatHistoryTurn(string Question, string Answer, int ImageCount = 0);

/// <summary>
/// The AI service's side of a conversation. The saved turns are used only when there is no thread to continue: a new
/// conversation, or one whose thread the AI service no longer has.
/// </summary>
public sealed record AiChatThread(
    string? ExternalThreadId,
    string? InstructionsHash,
    IReadOnlyList<AiChatHistoryTurn> SavedTurns)
{
    public const int MaxSavedTurns = 10;
}

public record AiChatImage(Func<Stream> OpenRead, long Length, string FileName = "")
{
    public const int MaxCount = 5;
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxPixels = 16_000_000;
}

public record AiChatResult(
    string? Reply,
    HttpStatusCode StatusCode,
    IReadOnlyList<string>? ImageContentTypes = null,
    string? ExternalThreadId = null,
    IReadOnlyList<AiGeneratedFileRef>? GeneratedFiles = null);

public sealed record AiGeneratedFileDownload(
    HttpStatusCode StatusCode,
    Stream? Stream = null,
    string? ContentType = null,
    string? ContentDisposition = null,
    string? ErrorMessage = null,
    IDisposable? ResponseOwner = null,
    long? SizeBytes = null);
