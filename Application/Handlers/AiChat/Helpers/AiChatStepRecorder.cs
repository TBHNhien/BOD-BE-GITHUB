using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Application.Interfaces.Services.AiChat;

namespace Application.Handlers.AiChat.Helpers;

/// <summary>
/// Follows the AG-UI events sent to the dashboard and keeps the reply as the user saw it, so a reloaded chat shows the same
/// texts, charts and cards. Cards (ui_* calls, and ```openui blocks in the text) are kept whole. Of the other tools only what their status line shows is kept,
/// plus the documents a card can link to: customer, user and revenue data the AI looked up is not stored here.
/// </summary>
public sealed partial class AiChatStepRecorder
{
    private const string CardPrefix = "ui_";
    private const string ListDocumentsTool = "list_documents";

    private static readonly string[] ShownArguments = ["search", "source", "documentId"];
    private static readonly string[] ShownResults =
    [
        "error", "totalReturned", "documentsListed", "source", "documentId", "fileName", "sizeBytes",
        "companyName", "name", "fullName", "nickName"
    ];
    private static readonly string[] CountedResults = ["customers", "leads"];
    private static readonly string[] DocumentFields = ["source", "documentId", "title", "fileName", "fileType", "folderPath", "webUrl"];

    private readonly List<Entry> _entries = [];

    public void Observe(AgUiEvent ev)
    {
        switch (ev.Type)
        {
            case "TEXT_MESSAGE_START":
                _entries.Add(new Entry { MessageId = ev.MessageId });
                break;
            case "TEXT_MESSAGE_CONTENT":
                _entries.FindLast(e => e.MessageId is not null && e.MessageId == ev.MessageId)?.Content.Append(ev.Delta);
                break;
            case "TOOL_CALL_START":
                var call = new Entry { ToolCallId = ev.ToolCallId, ToolName = ev.ToolCallName };
                // The dashboard puts the status lines of a message above its text.
                var parent = call.IsCard || ev.ParentMessageId is null
                    ? -1
                    : _entries.FindLastIndex(e => e.MessageId == ev.ParentMessageId);
                _entries.Insert(parent < 0 ? _entries.Count : parent, call);
                break;
            case "TOOL_CALL_ARGS":
                FindCall(ev.ToolCallId)?.Content.Append(ev.Delta);
                break;
            case "TOOL_CALL_RESULT" when FindCall(ev.ToolCallId) is { } finished:
                finished.Result = ev.Content;
                break;
        }
    }

    public IReadOnlyList<AiChatStep> ToSteps()
    {
        var mentioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var card in _entries.Where(e => e.IsCard))
            CollectValues(TryParse(card.Content.ToString()), mentioned);
        foreach (var text in _entries.Where(e => e.ToolCallId is null))
            CollectOpenUiValues(text.Content.ToString(), mentioned);

        var steps = new List<AiChatStep>(_entries.Count);
        foreach (var entry in _entries)
        {
            var content = Clean(entry.Content.ToString());
            if (entry.ToolCallId is null)
            {
                if (!string.IsNullOrWhiteSpace(content))
                    steps.Add(new AiChatStep(Text: content));
            }
            else if (entry.IsCard)
            {
                steps.Add(new AiChatStep(null, entry.ToolCallId, entry.ToolName, content, entry.Result is null ? null : Clean(entry.Result)));
            }
            else
            {
                var arguments = Pick(TryParse(content) as JsonObject, ShownArguments).ToJsonString();
                var result = ShownResult(entry, mentioned).ToJsonString();
                steps.Add(new AiChatStep(null, entry.ToolCallId, entry.ToolName, arguments, result));
            }
        }

        return steps;
    }

    private Entry? FindCall(string? id) => id is null ? null : _entries.FindLast(e => e.ToolCallId == id);

    private static JsonObject ShownResult(Entry entry, HashSet<string> mentioned)
    {
        var result = TryParse(entry.Result) as JsonObject;
        var shown = Pick(result, ShownResults);
        if (result is null)
            return shown;

        foreach (var name in CountedResults)
        {
            if (result[name] is JsonArray items)
                shown[name] = new JsonArray(items.Select(_ => (JsonNode)new JsonObject()).ToArray());
        }

        if (result["roles"] is JsonArray roles)
            shown["roles"] = new JsonArray(roles.OfType<JsonObject>().Select(role => (JsonNode)Pick(role, ["name"])).ToArray());

        // The document list is on screen in full. A catalog can hold hundreds, so only those a card names are kept.
        var documents = FindDocuments(result)
            .Where(d => entry.ToolName == ListDocumentsTool ||
                new[] { d["title"], d["fileName"], d["documentId"] }.Any(value => value is not null && mentioned.Contains(value.ToString().Trim())))
            .Select(d =>
            {
                var document = Pick(d, DocumentFields);
                if (document["webUrl"] is null && d["metadata"]?["webUrl"] is JsonValue webUrl)
                    document["webUrl"] = webUrl.DeepClone();
                return (JsonNode)document;
            })
            .ToArray();
        if (documents.Length > 0)
            shown["documents"] = new JsonArray(documents);

        return shown;
    }

    private static IEnumerable<JsonObject> FindDocuments(JsonNode? node) => node switch
    {
        JsonArray items => items.SelectMany(FindDocuments),
        JsonObject item when item["source"] is JsonValue && item["documentId"] is JsonValue => [item],
        JsonObject item => item.SelectMany(property => FindDocuments(property.Value)),
        _ => []
    };

    private static void CollectValues(JsonNode? node, HashSet<string> values)
    {
        switch (node)
        {
            case JsonArray items:
                foreach (var item in items)
                    CollectValues(item, values);
                break;
            case JsonObject item:
                foreach (var property in item)
                    CollectValues(property.Value, values);
                break;
            case JsonValue value:
                values.Add(value.ToString().Trim());
                break;
        }
    }

    /// <summary>The texts and numbers in the ```openui blocks of a reply: the cards the AI wrote without a tool call.</summary>
    private static void CollectOpenUiValues(string text, HashSet<string> values)
    {
        foreach (Match block in OpenUiBlockRegex().Matches(text))
        {
            foreach (Match value in OpenUiValueRegex().Matches(block.Groups[1].Value))
            {
                // An OpenUI Lang string is written as a JSON string.
                var literal = value.Value.StartsWith('"') ? (TryParse(value.Value) as JsonValue)?.ToString() : value.Value;
                if (!string.IsNullOrWhiteSpace(literal))
                    values.Add(literal.Trim());
            }
        }
    }

    [GeneratedRegex(@"```openui(?:-lang)?[ \t]*\r?\n(.*?)(?:^```|\z)", RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex OpenUiBlockRegex();

    [GeneratedRegex(@"""(?:\\.|[^""\\])*""|\b\d+\b", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex OpenUiValueRegex();

    private static JsonObject Pick(JsonObject? from, IEnumerable<string> names)
    {
        var picked = new JsonObject();
        foreach (var name in names)
        {
            if (from?[name] is JsonValue value)
                picked[name] = value.DeepClone();
        }

        return picked;
    }

    private static JsonNode? TryParse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            // The AI writes the arguments: a repeated key fails here, not later when the node is read.
            return JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>PostgreSQL cannot store a NUL character.</summary>
    private static string Clean(string text) => text.Replace("\0", string.Empty);

    private sealed class Entry
    {
        public string? MessageId { get; init; }
        public string? ToolCallId { get; init; }
        public string? ToolName { get; init; }
        public StringBuilder Content { get; } = new();
        public string? Result { get; set; }
        public bool IsCard => ToolName?.StartsWith(CardPrefix, StringComparison.Ordinal) == true;
    }
}
