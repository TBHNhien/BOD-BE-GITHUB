using Application.Interfaces.Services.Mcp;

namespace Application.Interfaces.Services.AiChat;

public interface IAiDocumentToolExecutor
{
    IReadOnlyList<AiToolDefinition> GetToolDefinitions(McpCallerPermissions caller);

    Task<AiToolExecutionResult> ExecuteAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken);
}

public sealed record AiToolDefinition(
    string Name,
    string Description,
    object ParametersSchema);

public sealed record AiToolExecutionResult(
    string ContentJson,
    AiToolFileAttachment? FileAttachment = null);

public sealed record AiToolFileAttachment(
    string FileName,
    string ContentType,
    string DataUrl,
    bool IsImage);
