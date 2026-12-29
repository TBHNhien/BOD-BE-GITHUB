using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Configs;
using Application.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace WebApi.Endpoints;

public class SharePointWebhookEndpoint : IEndpoint
{
    private static readonly JsonSerializerOptions PayloadJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/api/webhooks/sharepoint", ReceiveNotificationAsync)
            .AllowAnonymous()
            .DisableAntiforgery()
            .WithTags("Webhooks")
            .WithName("SharePoint.Webhook")
            .WithSummary("Receive Microsoft Graph change and lifecycle notifications for SharePoint documents")
            .Produces(StatusCodes.Status200OK, contentType: "text/plain")
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return endpoint;
    }

    private static async Task<IResult> ReceiveNotificationAsync(
        HttpContext context,
        IOptions<SharePointSyncConfig> options,
        ISharePointDocumentClient sharePointClient,
        ISharePointWebhookSyncCoordinator coordinator,
        ILogger<SharePointWebhookEndpoint> logger,
        CancellationToken cancellationToken)
    {
        var config = options.Value;
        var isServerWebhookEnabled = config.Enabled && config.WebhookEnabled;
        var isUserEnabled = isServerWebhookEnabled && await sharePointClient.IsUserEnabledAsync(cancellationToken);

        // Microsoft Graph subscription validation handshake sends ?validationToken=... and expects raw text/plain 200 OK.
        if (context.Request.Query.TryGetValue("validationToken", out var tokenValues))
        {
            if (!isUserEnabled)
            {
                logger.LogDebug("Rejected SharePoint webhook validation handshake because SharePoint sync or webhook is disabled.");
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            var token = tokenValues.FirstOrDefault();
            if (!string.IsNullOrEmpty(token) && token.Length <= 2048)
            {
                logger.LogInformation("Responding to Microsoft Graph SharePoint webhook validation handshake.");
                return Results.Text(token, "text/plain", Encoding.UTF8);
            }

            return Results.BadRequest();
        }

        if (!isServerWebhookEnabled)
        {
            logger.LogDebug("Ignored SharePoint webhook request because webhook sync is disabled on server.");
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (!isUserEnabled)
        {
            logger.LogDebug("Ignored SharePoint webhook notification because SharePoint sync is disabled by user.");
            return Results.Accepted();
        }

        SharePointWebhookPayload? payload;
        try
        {
            payload = await JsonSerializer.DeserializeAsync<SharePointWebhookPayload>(
                context.Request.Body,
                PayloadJsonOptions,
                cancellationToken);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid JSON payload received on SharePoint webhook endpoint.");
            return Results.BadRequest();
        }

        if (payload?.Value == null || payload.Value.Count == 0)
            return Results.Accepted();

        var expectedClientState = config.WebhookClientState?.Trim();
        var acceptedCount = 0;

        foreach (var item in payload.Value)
        {
            if (!string.IsNullOrEmpty(expectedClientState)
                && !FixedTimeEquals(expectedClientState, item.ClientState))
            {
                logger.LogWarning(
                    "Rejected SharePoint webhook notification due to clientState mismatch (subscription={SubscriptionId}).",
                    item.SubscriptionId ?? "-");
                continue;
            }

            acceptedCount++;

            if (!string.IsNullOrWhiteSpace(item.LifecycleEvent))
            {
                coordinator.NotifyLifecycleEvent(item.LifecycleEvent, item.SubscriptionId);
            }
            else
            {
                coordinator.NotifyChange(item.SubscriptionId, item.Resource);
            }
        }

        if (acceptedCount == 0)
            return Results.Unauthorized();

        return Results.Accepted();
    }

    private static bool FixedTimeEquals(string expected, string? actual)
    {
        if (string.IsNullOrEmpty(actual))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private sealed class SharePointWebhookPayload
    {
        [JsonPropertyName("value")]
        public List<SharePointWebhookNotificationItem>? Value { get; set; }
    }

    private sealed class SharePointWebhookNotificationItem
    {
        [JsonPropertyName("subscriptionId")]
        public string? SubscriptionId { get; set; }

        [JsonPropertyName("clientState")]
        public string? ClientState { get; set; }

        [JsonPropertyName("changeType")]
        public string? ChangeType { get; set; }

        [JsonPropertyName("resource")]
        public string? Resource { get; set; }

        [JsonPropertyName("lifecycleEvent")]
        public string? LifecycleEvent { get; set; }
    }
}
