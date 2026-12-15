using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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

    public async Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        McpCallerPermissions? toolCaller = null)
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

        var messages = new List<object>
        {
            new ChatUserMessage("user", content)
        };

        var endpointUri = new Uri(baseUri, "/v1/chat/completions");

        try
        {
            for (var round = 0; round <= MaxToolRounds; round++)
            {
                var allowTools = openAiTools.Length > 0 && round < MaxToolRounds;
                var requestBody = new ChatRequest(
                    config.Model,
                    messages,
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

    private sealed record ChatRequest(
        string Model,
        List<object> Messages,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChatTool[]? Tools = null,
        [property: JsonPropertyName("tool_choice"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ToolChoice = null);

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
