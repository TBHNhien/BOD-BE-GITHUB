using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class AiChatClient(HttpClient httpClient, IOptions<AiChatConfig> options, ILogger<AiChatClient> logger)
    : IAiChatClient
{
    public async Task<AiChatResult> SendAsync(string message, CancellationToken cancellationToken)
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

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUri, "/v1/chat/completions"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new ChatRequest(config.Model, [new ChatMessage("user", message)]));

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
                return new AiChatResult(reply, HttpStatusCode.OK);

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

    private sealed record ChatRequest(string Model, ChatMessage[] Messages);
    private sealed record ChatMessage(string Role, string Content);
    private sealed record ChatResponse(ChatChoice[]? Choices);
    private sealed record ChatChoice(ChatMessage? Message);
}
