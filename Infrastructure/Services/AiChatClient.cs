using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace Infrastructure.Services;

public class AiChatClient(
    HttpClient httpClient,
    IOptions<AiChatConfig> options,
    IAiDocumentToolExecutor toolExecutor,
    ILogger<AiChatClient> logger)
    : IAiChatClient
{
    private const int MaxToolRounds = 5;
    private const int MaxHistoryTotalChars = 24_000;
    private const int MaxHistoryTurnChars = 4_000;

    public async Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        McpCallerPermissions? toolCaller = null,
        IReadOnlyList<AiChatHistoryTurn>? history = null)
    {
        var config = options.Value;
        var apiKey = config.ApiKey?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Any(char.IsWhiteSpace) ||
            string.IsNullOrWhiteSpace(config.Model) ||
            !Uri.TryCreate(config.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps || baseUri.UserInfo.Length != 0)
        {
            logger.LogWarning("AI chat configuration is missing or invalid");
            return new AiChatResult(null, HttpStatusCode.ServiceUnavailable);
        }

        object content = message;
        var imageContentTypes = new List<string>(images.Count);
        if (images.Count > 0)
        {
            var parts = new List<ChatContentPart>(images.Count + 1)
            {
                new("text", Text: message)
            };
            foreach (var image in images)
            {
                var (dataUrl, mimeType, status) = await ReadImageDataUrlAsync(image, cancellationToken);
                if (dataUrl is null || mimeType is null)
                    return new AiChatResult(null, status);

                imageContentTypes.Add(mimeType);
                parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(dataUrl)));
            }
            content = parts;
        }

        var openAiTools = toolCaller is not null
            ? toolExecutor.GetToolDefinitions(toolCaller)
                .Select(t => new ChatTool("function", new ChatToolFunction(t.Name, t.Description, t.ParametersSchema)))
                .ToArray()
            : [];

        var messages = BuildHistoryMessages(history);
        messages.Add(new ChatUserMessage("user", content));

        var openAiUserId = toolCaller is not null ? $"bod-user-{toolCaller.UserId}" : null;
        var endpointUri = new Uri(baseUri, "/v1/chat/completions");

        try
        {
            for (var round = 0; round <= MaxToolRounds; round++)
            {
                var allowTools = openAiTools.Length > 0 && round < MaxToolRounds;
                var requestBody = new ChatRequest(
                    config.Model,
                    messages,
                    User: openAiUserId,
                    Tools: allowTools ? openAiTools : null,
                    ToolChoice: allowTools ? "auto" : null);

                using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                request.Content = JsonContent.Create(requestBody);

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("AI chat returned HTTP {StatusCode} on round {Round}", (int)response.StatusCode, round);
                    return new AiChatResult(null, response.StatusCode == HttpStatusCode.TooManyRequests
                        ? HttpStatusCode.TooManyRequests
                        : HttpStatusCode.BadGateway);
                }

                var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
                var replyMessage = body?.Choices?.FirstOrDefault()?.Message;
                if (replyMessage is null)
                {
                    logger.LogWarning("AI chat returned empty choice message on round {Round}", round);
                    return new AiChatResult(null, HttpStatusCode.BadGateway);
                }

                if (allowTools && toolCaller is not null && replyMessage.ToolCalls is { Length: > 0 } toolCalls)
                {
                    messages.Add(new ChatAssistantToolMessage("assistant", replyMessage.Content, toolCalls));

                    var attachments = new List<AiToolFileAttachment>();
                    foreach (var toolCall in toolCalls)
                    {
                        var toolName = toolCall.Function?.Name ?? string.Empty;
                        logger.LogInformation("Executing AI document tool {ToolName} (round {Round}) for user {UserId}",
                            toolName, round + 1, toolCaller.UserId);

                        var toolResult = await toolExecutor.ExecuteAsync(
                            toolCaller,
                            toolName,
                            toolCall.Function?.Arguments,
                            cancellationToken);

                        messages.Add(new ChatToolResultMessage("tool", toolCall.Id, toolResult.ContentJson));

                        if (toolResult.FileAttachment is not null)
                            attachments.Add(toolResult.FileAttachment);
                    }

                    if (attachments.Count > 0)
                    {
                        var attachmentParts = new List<ChatContentPart>(attachments.Count + 1)
                        {
                            new("text", Text: "Attached authorized document file(s) retrieved by get_document_file for your analysis.")
                        };

                        foreach (var attachment in attachments)
                        {
                            if (attachment.IsImage)
                            {
                                attachmentParts.Add(new ChatContentPart(
                                    "image_url",
                                    ImageUrl: new ChatImageUrl(attachment.DataUrl)));
                            }
                            else
                            {
                                attachmentParts.Add(new ChatContentPart(
                                    "file",
                                    File: new ChatFilePart(attachment.FileName, attachment.DataUrl)));
                            }
                        }

                        messages.Add(new ChatUserMessage("user", attachmentParts));
                    }

                    continue;
                }

                var reply = replyMessage.Content;
                if (!string.IsNullOrWhiteSpace(reply) && !reply.Contains('\0'))
                    return new AiChatResult(reply, HttpStatusCode.OK, imageContentTypes);

                logger.LogWarning("AI chat returned no usable answer on round {Round}", round);
                return new AiChatResult(null, HttpStatusCode.BadGateway);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI chat request timed out");
            return new AiChatResult(null, HttpStatusCode.GatewayTimeout);
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("AI chat request failed at the HTTP transport");
        }
        catch (JsonException)
        {
            logger.LogWarning("AI chat returned invalid JSON");
        }

        return new AiChatResult(null, HttpStatusCode.BadGateway);
    }

    public async Task<AgUiStreamResult> StreamAgUiAsync(
        AgUiRunAgentInput input,
        McpCallerPermissions toolCaller,
        Func<AgUiEvent, CancellationToken, Task> emitEventAsync,
        CancellationToken cancellationToken)
    {
        var threadId = string.IsNullOrWhiteSpace(input.ThreadId) ? $"thread_{Guid.NewGuid():N}" : input.ThreadId.Trim();
        var runId = string.IsNullOrWhiteSpace(input.RunId) ? $"run_{Guid.NewGuid():N}" : input.RunId.Trim();

        await emitEventAsync(AgUiEvent.RunStarted(threadId, runId), cancellationToken);

        var config = options.Value;
        var apiKey = config.ApiKey?.Trim();
        if (string.IsNullOrEmpty(apiKey) || apiKey.Any(char.IsWhiteSpace) ||
            string.IsNullOrWhiteSpace(config.Model) ||
            !Uri.TryCreate(config.BaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps || baseUri.UserInfo.Length != 0)
        {
            logger.LogWarning("AI chat configuration is missing or invalid during AG-UI stream");
            await emitEventAsync(AgUiEvent.RunError("AI service is currently unavailable.", "SERVICE_UNAVAILABLE"), cancellationToken);
            return new AgUiStreamResult(false, null, "AI service is currently unavailable.");
        }

        var backendToolDefs = toolExecutor.GetToolDefinitions(toolCaller);
        var backendToolNames = backendToolDefs
            .Select(t => t.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var combinedTools = new List<ChatTool>(backendToolDefs.Count + input.Tools.Count);
        foreach (var def in backendToolDefs)
            combinedTools.Add(new ChatTool("function", new ChatToolFunction(def.Name, def.Description, def.ParametersSchema)));

        foreach (var feTool in input.Tools)
        {
            if (string.IsNullOrWhiteSpace(feTool.Name) || backendToolNames.Contains(feTool.Name))
                continue;

            object parameters = feTool.Parameters is { ValueKind: JsonValueKind.Object } p
                ? p
                : new { type = "object", properties = new { } };

            combinedTools.Add(new ChatTool("function", new ChatToolFunction(feTool.Name.Trim(), feTool.Description ?? string.Empty, parameters)));
        }

        var messages = BuildAgUiUpstreamMessages(input);
        if (messages.Count == 0)
        {
            await emitEventAsync(AgUiEvent.RunError("At least one message is required.", "BAD_REQUEST"), cancellationToken);
            return new AgUiStreamResult(false, null, "At least one message is required.");
        }

        var openAiUserId = $"bod-user-{toolCaller.UserId}";
        var endpointUri = new Uri(baseUri, "/v1/chat/completions");
        var fullAssistantText = new StringBuilder();

        try
        {
            for (var round = 0; round <= MaxToolRounds; round++)
            {
                var allowTools = combinedTools.Count > 0 && round < MaxToolRounds;
                var requestBody = new ChatRequest(
                    config.Model,
                    messages,
                    User: openAiUserId,
                    Tools: allowTools ? combinedTools.ToArray() : null,
                    ToolChoice: allowTools ? "auto" : null,
                    Stream: true);

                using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
                request.Content = JsonContent.Create(requestBody);

                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("AI chat stream returned HTTP {StatusCode} on round {Round}", (int)response.StatusCode, round);
                    var code = response.StatusCode == HttpStatusCode.TooManyRequests ? "RATE_LIMITED" : "BAD_GATEWAY";
                    var errMsg = response.StatusCode == HttpStatusCode.TooManyRequests
                        ? "AI service is busy, please try again later."
                        : "AI service returned an error.";
                    await emitEventAsync(AgUiEvent.RunError(errMsg, code), cancellationToken);
                    return new AgUiStreamResult(false, null, errMsg);
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var reader = new StreamReader(stream, Encoding.UTF8);

                string? activeTextMessageId = null;
                var roundText = new StringBuilder();
                var toolAccumulators = new Dictionary<int, StreamingToolCallAccumulator>();

                while (await reader.ReadLineAsync(cancellationToken) is { } line)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith(':'))
                        continue;

                    if (!line.StartsWith("data:", StringComparison.Ordinal))
                        continue;

                    var data = line[5..].Trim();
                    if (data == "[DONE]")
                        break;

                    StreamChatChunk? chunk;
                    try
                    {
                        chunk = JsonSerializer.Deserialize<StreamChatChunk>(data, StreamJsonOptions);
                    }
                    catch (JsonException)
                    {
                        continue;
                    }

                    var delta = chunk?.Choices?.FirstOrDefault()?.Delta;
                    if (delta is null)
                        continue;

                    if (!string.IsNullOrEmpty(delta.Content))
                    {
                        if (activeTextMessageId is null)
                        {
                            activeTextMessageId = $"msg_{Guid.NewGuid():N}";
                            await emitEventAsync(AgUiEvent.TextMessageStart(activeTextMessageId), cancellationToken);
                        }

                        roundText.Append(delta.Content);
                        fullAssistantText.Append(delta.Content);
                        await emitEventAsync(AgUiEvent.TextMessageContent(activeTextMessageId, delta.Content), cancellationToken);
                    }

                    if (delta.ToolCalls is { Length: > 0 })
                    {
                        foreach (var tcDelta in delta.ToolCalls)
                        {
                            if (!toolAccumulators.TryGetValue(tcDelta.Index, out var acc))
                            {
                                acc = new StreamingToolCallAccumulator
                                {
                                    Id = !string.IsNullOrWhiteSpace(tcDelta.Id) ? tcDelta.Id : $"call_{Guid.NewGuid():N}"
                                };
                                toolAccumulators[tcDelta.Index] = acc;
                            }
                            else if (!string.IsNullOrWhiteSpace(tcDelta.Id))
                            {
                                acc.Id = tcDelta.Id;
                            }

                            if (!string.IsNullOrEmpty(tcDelta.Function?.Name))
                                acc.Name += tcDelta.Function.Name;

                            if (!acc.Started && !string.IsNullOrWhiteSpace(acc.Name))
                            {
                                acc.Started = true;
                                await emitEventAsync(AgUiEvent.ToolCallStart(acc.Id, acc.Name, activeTextMessageId), cancellationToken);
                                if (acc.PendingArgs.Length > 0)
                                {
                                    await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, acc.PendingArgs.ToString()), cancellationToken);
                                    acc.PendingArgs.Clear();
                                }
                            }

                            if (!string.IsNullOrEmpty(tcDelta.Function?.Arguments))
                            {
                                acc.Arguments.Append(tcDelta.Function.Arguments);
                                if (acc.Started)
                                    await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, tcDelta.Function.Arguments), cancellationToken);
                                else
                                    acc.PendingArgs.Append(tcDelta.Function.Arguments);
                            }
                        }
                    }
                }

                if (activeTextMessageId is not null)
                    await emitEventAsync(AgUiEvent.TextMessageEnd(activeTextMessageId), cancellationToken);

                var orderedToolCalls = toolAccumulators
                    .OrderBy(kv => kv.Key)
                    .Select(kv => kv.Value)
                    .Where(a => !string.IsNullOrWhiteSpace(a.Name))
                    .ToList();

                foreach (var acc in orderedToolCalls)
                {
                    if (!acc.Started)
                    {
                        acc.Started = true;
                        await emitEventAsync(AgUiEvent.ToolCallStart(acc.Id, acc.Name, activeTextMessageId), cancellationToken);
                        if (acc.PendingArgs.Length > 0)
                            await emitEventAsync(AgUiEvent.ToolCallArgs(acc.Id, acc.PendingArgs.ToString()), cancellationToken);
                    }
                    await emitEventAsync(AgUiEvent.ToolCallEnd(acc.Id), cancellationToken);
                }

                if (orderedToolCalls.Count == 0 || !allowTools)
                {
                    await emitEventAsync(AgUiEvent.RunFinished(threadId, runId), cancellationToken);
                    return new AgUiStreamResult(true, fullAssistantText.ToString());
                }

                var chatToolCalls = orderedToolCalls
                    .Select(a => new ChatToolCall(a.Id, "function", new ChatToolCallFunction(a.Name, a.Arguments.ToString())))
                    .ToArray();

                var backendCalls = chatToolCalls.Where(c => backendToolNames.Contains(c.Function.Name)).ToList();
                var hasFrontendCalls = chatToolCalls.Length > backendCalls.Count;

                messages.Add(new ChatAssistantToolMessage(
                    "assistant",
                    roundText.Length > 0 ? roundText.ToString() : null,
                    chatToolCalls));

                var attachments = new List<AiToolFileAttachment>();
                foreach (var backendCall in backendCalls)
                {
                    logger.LogInformation("Executing AI document tool {ToolName} (AG-UI round {Round}) for user {UserId}",
                        backendCall.Function.Name, round + 1, toolCaller.UserId);

                    var toolResult = await toolExecutor.ExecuteAsync(
                        toolCaller,
                        backendCall.Function.Name,
                        backendCall.Function.Arguments,
                        cancellationToken);

                    messages.Add(new ChatToolResultMessage("tool", backendCall.Id, toolResult.ContentJson));
                    await emitEventAsync(
                        AgUiEvent.ToolCallResult($"tool_{Guid.NewGuid():N}", backendCall.Id, toolResult.ContentJson),
                        cancellationToken);

                    if (toolResult.FileAttachment is not null)
                        attachments.Add(toolResult.FileAttachment);
                }

                if (hasFrontendCalls)
                {
                    // Hand control back to CopilotKit so the frontend can execute/render GenUI tools.
                    await emitEventAsync(AgUiEvent.RunFinished(threadId, runId), cancellationToken);
                    return new AgUiStreamResult(true, fullAssistantText.ToString());
                }

                if (attachments.Count > 0)
                {
                    var attachmentParts = new List<ChatContentPart>(attachments.Count + 1)
                    {
                        new("text", Text: "Attached authorized document file(s) retrieved by get_document_file for your analysis.")
                    };

                    foreach (var attachment in attachments)
                    {
                        if (attachment.IsImage)
                            attachmentParts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(attachment.DataUrl)));
                        else
                            attachmentParts.Add(new ChatContentPart("file", File: new ChatFilePart(attachment.FileName, attachment.DataUrl)));
                    }

                    messages.Add(new ChatUserMessage("user", attachmentParts));
                }
            }

            await emitEventAsync(AgUiEvent.RunFinished(threadId, runId), cancellationToken);
            return new AgUiStreamResult(true, fullAssistantText.ToString());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("AI chat AG-UI stream timed out");
            await emitEventAsync(AgUiEvent.RunError("AI request timed out.", "GATEWAY_TIMEOUT"), cancellationToken);
            return new AgUiStreamResult(false, null, "AI request timed out.");
        }
        catch (OperationCanceledException)
        {
            return new AgUiStreamResult(false, fullAssistantText.ToString(), "Client disconnected.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI chat AG-UI stream failed unexpectedly");
            await emitEventAsync(AgUiEvent.RunError("AI streaming failed.", "STREAM_ERROR"), cancellationToken);
            return new AgUiStreamResult(false, null, "AI streaming failed.");
        }
    }

    private static async Task<(string? DataUrl, string? MimeType, HttpStatusCode Status)> ReadImageDataUrlAsync(
        AiChatImage image, CancellationToken cancellationToken)
    {
        if (image.Length <= 0)
            return (null, null, HttpStatusCode.BadRequest);
        if (image.Length > AiChatImage.MaxBytes)
            return (null, null, HttpStatusCode.RequestEntityTooLarge);

        try
        {
            var bytes = new byte[(int)image.Length];
            await using (var stream = image.OpenRead())
            {
                await stream.ReadExactlyAsync(bytes, cancellationToken);
            }

            using var buffer = new MemoryStream(bytes, writable: false);
            var format = await Image.DetectFormatAsync(buffer, cancellationToken);
            var mimeType = format.DefaultMimeType;
            if (mimeType is not ("image/jpeg" or "image/png" or "image/webp"))
                return (null, null, HttpStatusCode.UnsupportedMediaType);

            var decoderOptions = new DecoderOptions { SkipMetadata = true, MaxFrames = 1 };
            buffer.Position = 0;
            var info = await Image.IdentifyAsync(decoderOptions, buffer, cancellationToken);
            if ((long)info.Width * info.Height > AiChatImage.MaxPixels)
                return (null, null, HttpStatusCode.RequestEntityTooLarge);

            buffer.Position = 0;
            using (await Image.LoadAsync(decoderOptions, buffer, cancellationToken))
            {
                return ($"data:{mimeType};base64,{Convert.ToBase64String(bytes)}", mimeType, HttpStatusCode.OK);
            }
        }
        catch (Exception exception) when (exception is UnknownImageFormatException or InvalidImageContentException
            or EndOfStreamException or NotSupportedException)
        {
            return (null, null, HttpStatusCode.UnsupportedMediaType);
        }
    }

    private static List<object> BuildHistoryMessages(IReadOnlyList<AiChatHistoryTurn>? history)
    {
        if (history is null or { Count: 0 })
            return [];

        // Select newest turns first while staying within the character budget, then emit chronologically.
        var selected = new List<(string Question, string Answer)>(history.Count);
        var usedChars = 0;

        for (var i = history.Count - 1; i >= 0; i--)
        {
            var turn = history[i];
            var question = FormatHistoryQuestion(turn.Question, turn.ImageCount);
            var answer = ClipHistoryText(turn.Answer);
            if (string.IsNullOrWhiteSpace(question) && string.IsNullOrWhiteSpace(answer))
                continue;

            var turnChars = question.Length + answer.Length;
            if (selected.Count > 0 && usedChars + turnChars > MaxHistoryTotalChars)
                break;

            selected.Add((question, answer));
            usedChars += turnChars;
        }

        selected.Reverse();

        var result = new List<object>(selected.Count * 2 + 1);
        foreach (var (question, answer) in selected)
        {
            result.Add(new ChatUserMessage("user", question));
            if (!string.IsNullOrWhiteSpace(answer))
                result.Add(new ChatUserMessage("assistant", answer));
        }

        return result;
    }

    private static string FormatHistoryQuestion(string? question, int imageCount)
    {
        var trimmed = ClipHistoryText(question);
        if (imageCount <= 0)
            return trimmed;

        var imageTag = imageCount == 1
            ? "[Người dùng đính kèm 1 ảnh]"
            : $"[Người dùng đính kèm {imageCount} ảnh]";

        return string.IsNullOrWhiteSpace(trimmed)
            ? imageTag
            : $"{trimmed}\n{imageTag}";
    }

    private static string ClipHistoryText(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length <= MaxHistoryTurnChars)
            return trimmed;

        return trimmed[..MaxHistoryTurnChars] + "...[truncated]";
    }

    private static readonly JsonSerializerOptions StreamJsonOptions = new(JsonSerializerDefaults.Web);

    private static List<object> BuildAgUiUpstreamMessages(AgUiRunAgentInput input)
    {
        var messages = new List<object>();

        if (input.Context is { Count: > 0 })
        {
            var sb = new StringBuilder("Current UI context from BOD Dashboard:\n");
            foreach (var ctx in input.Context)
            {
                if (string.IsNullOrWhiteSpace(ctx.Description) && string.IsNullOrWhiteSpace(ctx.Value))
                    continue;
                sb.Append("- ").Append(ctx.Description).Append(": ").AppendLine(ctx.Value);
                if (sb.Length >= 8000)
                    break;
            }
            if (sb.Length > 45)
                messages.Add(new ChatUserMessage("system", sb.ToString()));
        }

        var sourceMessages = input.Messages.Count > 40
            ? input.Messages.Skip(input.Messages.Count - 40)
            : input.Messages;

        foreach (var msg in sourceMessages)
        {
            var role = string.IsNullOrWhiteSpace(msg.Role) ? "user" : msg.Role.Trim().ToLowerInvariant();
            if (role == "tool")
            {
                if (string.IsNullOrWhiteSpace(msg.ToolCallId))
                    continue;
                messages.Add(new ChatToolResultMessage("tool", msg.ToolCallId, ExtractAgUiTextContent(msg.Content)));
                continue;
            }

            if (role == "assistant" && msg.ToolCalls is { Count: > 0 })
            {
                var calls = msg.ToolCalls
                    .Where(tc => !string.IsNullOrWhiteSpace(tc.Id) && !string.IsNullOrWhiteSpace(tc.Function?.Name))
                    .Select(tc => new ChatToolCall(tc.Id, "function", new ChatToolCallFunction(tc.Function.Name, tc.Function.Arguments ?? "{}")))
                    .ToArray();

                var text = ExtractAgUiTextContent(msg.Content);
                if (calls.Length > 0)
                {
                    messages.Add(new ChatAssistantToolMessage("assistant", string.IsNullOrEmpty(text) ? null : text, calls));
                    continue;
                }
            }

            var content = ConvertAgUiContent(msg.Content);
            if (content is not null)
                messages.Add(new ChatUserMessage(role is "system" or "developer" or "assistant" ? role : "user", content));
        }

        return messages;
    }

    private static object? ConvertAgUiContent(JsonElement? element)
    {
        if (element is null || element.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;

        if (element.Value.ValueKind == JsonValueKind.String)
            return element.Value.GetString() ?? string.Empty;

        if (element.Value.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<ChatContentPart>();
            foreach (var item in element.Value.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                    continue;

                var type = item.TryGetProperty("type", out var tProp) ? tProp.GetString() : null;
                if (type == "text" && item.TryGetProperty("text", out var txtProp))
                {
                    var text = txtProp.GetString();
                    if (!string.IsNullOrEmpty(text))
                        parts.Add(new ChatContentPart("text", Text: text));
                }
                else if (type == "image_url" && item.TryGetProperty("image_url", out var imgProp) &&
                         imgProp.ValueKind == JsonValueKind.Object &&
                         imgProp.TryGetProperty("url", out var urlProp) &&
                         !string.IsNullOrWhiteSpace(urlProp.GetString()))
                {
                    parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(urlProp.GetString()!)));
                }
                else if (type == "binary" &&
                         item.TryGetProperty("mimeType", out var mimeProp) &&
                         item.TryGetProperty("data", out var dataProp))
                {
                    var mime = mimeProp.GetString();
                    var data = dataProp.GetString();
                    if (!string.IsNullOrWhiteSpace(mime) && !string.IsNullOrWhiteSpace(data) &&
                        mime.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    {
                        var dataUrl = data.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                            ? data
                            : $"data:{mime};base64,{data}";
                        parts.Add(new ChatContentPart("image_url", ImageUrl: new ChatImageUrl(dataUrl)));
                    }
                }
            }

            return parts.Count > 0 ? parts : string.Empty;
        }

        return element.Value.GetRawText();
    }

    private static string ExtractAgUiTextContent(JsonElement? element)
    {
        if (element is null || element.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return string.Empty;
        if (element.Value.ValueKind == JsonValueKind.String)
            return element.Value.GetString() ?? string.Empty;
        return element.Value.GetRawText();
    }

    private sealed class StreamingToolCallAccumulator
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool Started { get; set; }
        public StringBuilder Arguments { get; } = new();
        public StringBuilder PendingArgs { get; } = new();
    }

    private sealed record ChatRequest(
        string Model,
        List<object> Messages,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? User = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChatTool[]? Tools = null,
        [property: JsonPropertyName("tool_choice"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ToolChoice = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Stream = null);

    private sealed record StreamChatChunk(StreamChatChoice[]? Choices);
    private sealed record StreamChatChoice(StreamChatDelta? Delta);
    private sealed record StreamChatDelta(
        string? Content = null,
        [property: JsonPropertyName("tool_calls")] StreamChatToolCallDelta[]? ToolCalls = null);
    private sealed record StreamChatToolCallDelta(
        int Index,
        string? Id = null,
        StreamChatToolCallFunctionDelta? Function = null);
    private sealed record StreamChatToolCallFunctionDelta(
        string? Name = null,
        string? Arguments = null);

    private sealed record ChatTool(string Type, ChatToolFunction Function);
    private sealed record ChatToolFunction(string Name, string Description, object Parameters);

    private sealed record ChatUserMessage(string Role, object Content);

    private sealed record ChatAssistantToolMessage(
        string Role,
        string? Content,
        [property: JsonPropertyName("tool_calls")] ChatToolCall[] ToolCalls);

    private sealed record ChatToolResultMessage(
        string Role,
        [property: JsonPropertyName("tool_call_id")] string ToolCallId,
        string Content);

    private sealed record ChatContentPart(
        string Type,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
        [property: JsonPropertyName("image_url"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ChatImageUrl? ImageUrl = null,
        [property: JsonPropertyName("file"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ChatFilePart? File = null);

    private sealed record ChatImageUrl(string Url);

    private sealed record ChatFilePart(
        [property: JsonPropertyName("filename")] string Filename,
        [property: JsonPropertyName("file_data")] string FileData);

    private sealed record ChatResponse(ChatChoice[]? Choices);
    private sealed record ChatChoice(ChatReply? Message);

    private sealed record ChatReply(
        string? Content,
        [property: JsonPropertyName("tool_calls")] ChatToolCall[]? ToolCalls = null);

    private sealed record ChatToolCall(
        string Id,
        string Type,
        ChatToolCallFunction Function);

    private sealed record ChatToolCallFunction(
        string Name,
        string Arguments);
}
