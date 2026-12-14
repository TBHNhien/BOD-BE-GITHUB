using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace Infrastructure.Services;

public class AiChatClient(HttpClient httpClient, IOptions<AiChatConfig> options, ILogger<AiChatClient> logger)
    : IAiChatClient
{
    public async Task<AiChatResult> SendAsync(
        string message,
        IReadOnlyList<AiChatImage> images,
        CancellationToken cancellationToken,
        string? mcpAccessToken = null)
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
                new ChatContentPart("text", Text: message)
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

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, "/v1/chat/completions"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        if (!string.IsNullOrWhiteSpace(mcpAccessToken))
            request.Headers.TryAddWithoutValidation("X-BOD-MCP-Token", mcpAccessToken);
        request.Content = JsonContent.Create(new ChatRequest(config.Model, [new ChatUserMessage("user", content)]));

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("AI chat returned HTTP {StatusCode}", (int)response.StatusCode);
                return new AiChatResult(null, response.StatusCode == HttpStatusCode.TooManyRequests
                    ? HttpStatusCode.TooManyRequests
                    : HttpStatusCode.BadGateway);
            }

            var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            var reply = body?.Choices?.FirstOrDefault()?.Message?.Content;
            if (!string.IsNullOrWhiteSpace(reply) && !reply.Contains('\0'))
                return new AiChatResult(reply, HttpStatusCode.OK, imageContentTypes);

            logger.LogWarning("AI chat returned no usable answer");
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

    private sealed record ChatRequest(string Model, ChatUserMessage[] Messages);
    private sealed record ChatUserMessage(string Role, object Content);
    private sealed record ChatContentPart(
        string Type,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
        [property: JsonPropertyName("image_url"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        ChatImageUrl? ImageUrl = null);
    private sealed record ChatImageUrl(string Url);
    private sealed record ChatResponse(ChatChoice[]? Choices);
    private sealed record ChatChoice(ChatReply? Message);
    private sealed record ChatReply(string? Content);
}
