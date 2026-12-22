using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Interfaces.Services.AiChat;

/// <summary>
/// One piece of a saved reply, in the order the user saw it: a text, or a tool call the dashboard draws as a card or a
/// status line. Arguments and Result hold JSON text. A card without a result was never answered.
/// </summary>
public sealed record AiChatStep(
    string? Text = null,
    string? ToolCallId = null,
    string? ToolName = null,
    string? Arguments = null,
    string? Result = null);

public static class AiChatSteps
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string? ToJson(IReadOnlyCollection<AiChatStep> steps) =>
        steps.Count == 0 ? null : JsonSerializer.Serialize(steps, JsonOptions);

    /// <summary>Null for an exchange saved before steps were kept: only its answer text exists.</summary>
    public static List<AiChatStep>? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<List<AiChatStep>>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
