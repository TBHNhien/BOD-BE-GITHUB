using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Interfaces.Services.AiChat;

/// <summary>
/// AG-UI protocol RunAgentInput payload sent by CopilotKit / @ag-ui/client.
/// </summary>
public sealed class AgUiRunAgentInput
{
    public string? ThreadId { get; set; }
    public string? RunId { get; set; }
    public JsonElement? State { get; set; }
    public List<AgUiMessage> Messages { get; set; } = [];
    public List<AgUiFrontendTool> Tools { get; set; } = [];
    public List<AgUiContextItem> Context { get; set; } = [];
    public JsonElement? ForwardedProps { get; set; }
}

public sealed class AgUiMessage
{
    public string? Id { get; set; }
    public string Role { get; set; } = "user";
    public JsonElement? Content { get; set; }
    public string? Name { get; set; }
    public string? ToolCallId { get; set; }
    public List<AgUiToolCall>? ToolCalls { get; set; }
}

public sealed class AgUiToolCall
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = "function";
    public AgUiToolCallFunction Function { get; set; } = new();
}

public sealed class AgUiToolCallFunction
{
    public string Name { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
}

public sealed class AgUiFrontendTool
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public JsonElement? Parameters { get; set; }
}

public sealed class AgUiContextItem
{
    public string? Description { get; set; }
    public string? Value { get; set; }
}

/// <summary>
/// Outbound AG-UI SSE event payload serialized as `data: <json>\n\n`.
/// </summary>
public sealed record AgUiEvent(
    string Type,
    long Timestamp,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ThreadId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RunId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? MessageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Role = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Delta = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ToolCallId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ToolCallName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ParentMessageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Content = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Message = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code = null)
{
    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static AgUiEvent RunStarted(string threadId, string runId) =>
        new("RUN_STARTED", NowMs(), ThreadId: threadId, RunId: runId);

    public static AgUiEvent RunFinished(string threadId, string runId) =>
        new("RUN_FINISHED", NowMs(), ThreadId: threadId, RunId: runId);

    public static AgUiEvent RunError(string message, string? code = null) =>
        new("RUN_ERROR", NowMs(), Message: message, Code: code);

    public static AgUiEvent TextMessageStart(string messageId) =>
        new("TEXT_MESSAGE_START", NowMs(), MessageId: messageId, Role: "assistant");

    public static AgUiEvent TextMessageContent(string messageId, string delta) =>
        new("TEXT_MESSAGE_CONTENT", NowMs(), MessageId: messageId, Delta: delta);

    public static AgUiEvent TextMessageEnd(string messageId) =>
        new("TEXT_MESSAGE_END", NowMs(), MessageId: messageId);

    public static AgUiEvent ToolCallStart(string toolCallId, string toolCallName, string? parentMessageId = null) =>
        new("TOOL_CALL_START", NowMs(), ToolCallId: toolCallId, ToolCallName: toolCallName, ParentMessageId: parentMessageId);

    public static AgUiEvent ToolCallArgs(string toolCallId, string delta) =>
        new("TOOL_CALL_ARGS", NowMs(), ToolCallId: toolCallId, Delta: delta);

    public static AgUiEvent ToolCallEnd(string toolCallId) =>
        new("TOOL_CALL_END", NowMs(), ToolCallId: toolCallId);

    public static AgUiEvent ToolCallResult(string messageId, string toolCallId, string content) =>
        new("TOOL_CALL_RESULT", NowMs(), MessageId: messageId, ToolCallId: toolCallId, Content: content, Role: "tool");
}

public sealed record AiGeneratedFileRef(string AttachmentId, string? FileName = null);

public sealed record AgUiStreamResult(
    bool Succeeded,
    string? FinalAssistantText,
    string? ErrorMessage = null,
    string? ExternalThreadId = null,
    IReadOnlyList<AiGeneratedFileRef>? GeneratedFiles = null,
    string? InstructionsHash = null);
