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

    /// <summary>
    /// Why a tool marked <see cref="AiToolDefinition.RequiresApproval"/> would fail as called, or null. Asked before the
    /// approval card, so the user is never asked to approve something that is then refused.
    /// </summary>
    Task<string?> FindProblemBeforeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken);

    /// <summary>Text for the approval card shown before a tool marked <see cref="AiToolDefinition.RequiresApproval"/> runs.</summary>
    Task<AiApprovalPrompt> DescribeApprovalAsync(
        McpCallerPermissions caller,
        string toolName,
        string? argumentsJson,
        CancellationToken cancellationToken);
}

/// <param name="RequiresApproval">When true the chat never runs the tool directly: it asks the user first (HITL).</param>
public sealed record AiToolDefinition(
    string Name,
    string Description,
    object ParametersSchema,
    bool RequiresApproval = false);

/// <summary>Arguments of the <c>ui_confirm</c> card that stands in for a tool call waiting for approval.</summary>
public sealed record AiApprovalPrompt(
    string Title,
    string Message,
    string Details,
    string Risk,
    string ConfirmLabel,
    string RejectLabel);

public sealed record AiToolExecutionResult(
    string ContentJson,
    AiToolFileAttachment? FileAttachment = null);

public sealed record AiToolFileAttachment(
    string FileName,
    string ContentType,
    string DataUrl,
    bool IsImage);
