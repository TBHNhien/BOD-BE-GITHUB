using Application.Common.Configs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Services;
using Azure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;

namespace Infrastructure.Services;

public sealed class SharePointDocumentClient(
    IOptions<SharePointSyncConfig> options,
    IConfiguration configuration,
    IHttpContextAccessor httpContextAccessor,
    ILogger<SharePointDocumentClient> logger) : ISharePointDocumentClient
{
    private readonly SharePointSyncConfig _config = options.Value;

    public bool IsConfigured()
    {
        var (tenantId, clientId, clientSecret) = ResolveCredentials();
        return !string.IsNullOrWhiteSpace(tenantId)
            && !string.IsNullOrWhiteSpace(clientId)
            && !string.IsNullOrWhiteSpace(clientSecret)
            && !string.IsNullOrWhiteSpace(_config.SiteHostname)
            && !string.IsNullOrWhiteSpace(_config.SitePath);
    }

    public bool IsWebhookConfigured()
    {
        if (!_config.Enabled || !_config.WebhookEnabled || !IsConfigured())
            return false;

        return Uri.TryCreate(_config.WebhookNotificationUrl?.Trim(), UriKind.Absolute, out var uri)
            && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }

    private (string? TenantId, string? ClientId, string? ClientSecret) ResolveCredentials()
    {
        var tenantId = FirstNonEmpty(_config.TenantId, configuration["AzureConfig:AzureAd:TenantId"]);
        var clientId = FirstNonEmpty(_config.ClientId, configuration["AzureConfig:AzureAd:ClientId"]);
        var clientSecret = FirstNonEmpty(_config.ClientSecret, configuration["AzureConfig:AzureAd:ClientSecret"]);
        return (tenantId, clientId, clientSecret);
    }

    private GraphServiceClient CreateGraphClient()
    {
        var (tenantId, clientId, clientSecret) = ResolveCredentials();
        if (string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            throw new InvalidOperationException("SharePointSync Azure Entra ID credentials are not configured.");

        var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
        return new GraphServiceClient(credential);
    }

    private async Task<string> ResolveTargetDriveIdAsync(
        GraphServiceClient graphClient,
        CancellationToken cancellationToken)
    {
        var hostname = _config.SiteHostname!.Trim().TrimEnd('/');
        var sitePath = _config.SitePath!.Trim();
        if (!sitePath.StartsWith('/'))
            sitePath = "/" + sitePath;

        var siteKey = $"{hostname}:{sitePath}";
        var site = await graphClient.Sites[siteKey].GetAsync(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException($"SharePoint site '{siteKey}' was not found.");

        Drive? targetDrive = null;
        if (!string.IsNullOrWhiteSpace(_config.DriveName))
        {
            var drivesResponse = await graphClient.Sites[site.Id].Drives.GetAsync(cancellationToken: cancellationToken);
            targetDrive = drivesResponse?.Value?.FirstOrDefault(d =>
                string.Equals(d.Name, _config.DriveName.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        targetDrive ??= await graphClient.Sites[site.Id].Drive.GetAsync(cancellationToken: cancellationToken);
        if (targetDrive == null || string.IsNullOrWhiteSpace(targetDrive.Id))
            throw new InvalidOperationException($"SharePoint drive '{_config.DriveName}' was not found on site '{siteKey}'.");

        return targetDrive.Id;
    }

    public async Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default)
    {
        var graphClient = CreateGraphClient();
        var driveId = await ResolveTargetDriveIdAsync(graphClient, cancellationToken);
        DriveItem? rootItem;
        var rootFolderPath = _config.RootFolderPath?.Trim().Trim('/');
        if (!string.IsNullOrWhiteSpace(rootFolderPath))
        {
            rootItem = await graphClient.Drives[driveId].Root.ItemWithPath(rootFolderPath).GetAsync(cancellationToken: cancellationToken);
        }
        else
        {
            rootItem = await graphClient.Drives[driveId].Root.GetAsync(cancellationToken: cancellationToken);
        }

        if (rootItem == null || string.IsNullOrWhiteSpace(rootItem.Id))
            throw new InvalidOperationException("SharePoint root folder could not be resolved.");

        var folders = new List<SharePointFolderNode>();
        var files = new List<SharePointFileNode>();
        var visitedFolders = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<(string ItemId, string? ParentExternalId)>();
        queue.Enqueue((rootItem.Id, null));
        visitedFolders.Add(rootItem.Id);

        while (queue.Count > 0)
        {
            var (currentItemId, parentExternalId) = queue.Dequeue();

            var page = await graphClient.Drives[driveId].Items[currentItemId].Children
                .GetAsync(cancellationToken: cancellationToken);

            while (page != null)
            {
                if (page.Value != null)
                {
                    foreach (var item in page.Value)
                    {
                        if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Name))
                            continue;

                        if (item.Folder != null)
                        {
                            if (!visitedFolders.Add(item.Id))
                                continue;

                            folders.Add(new SharePointFolderNode(
                                ItemId: item.Id,
                                ParentItemId: parentExternalId,
                                Name: item.Name.Trim(),
                                WebUrl: item.WebUrl,
                                LastModifiedUtc: item.LastModifiedDateTime?.UtcDateTime));

                            queue.Enqueue((item.Id, item.Id));
                        }
                        else if (item.File != null)
                        {
                            var name = item.Name.Trim();
                            if (name.StartsWith("~$", StringComparison.Ordinal))
                                continue;

                            if (!DocumentFileValidation.HasSupportedExtension(name))
                            {
                                logger.LogDebug("Skipping unsupported SharePoint file extension: {FileName}", name);
                                continue;
                            }

                            var contentType = !string.IsNullOrWhiteSpace(item.File.MimeType)
                                ? item.File.MimeType
                                : DocumentFileValidation.GetContentType(name);

                            files.Add(new SharePointFileNode(
                                DriveId: driveId,
                                ItemId: item.Id,
                                ParentItemId: parentExternalId,
                                Name: name,
                                ETag: item.ETag,
                                Size: item.Size ?? 0L,
                                ContentType: contentType,
                                WebUrl: item.WebUrl,
                                LastModifiedUtc: item.LastModifiedDateTime?.UtcDateTime));
                        }
                    }
                }

                page = !string.IsNullOrWhiteSpace(page.OdataNextLink)
                    ? await graphClient.Drives[driveId].Items[currentItemId].Children
                        .WithUrl(page.OdataNextLink)
                        .GetAsync(cancellationToken: cancellationToken)
                    : null;
            }
        }

        return new SharePointLibrarySnapshot(driveId, folders, files);
    }

    public async Task<Stream> OpenFileStreamAsync(string driveId, string itemId, CancellationToken cancellationToken = default)
    {
        var graphClient = CreateGraphClient();
        var stream = await graphClient.Drives[driveId].Items[itemId].Content
            .GetAsync(cancellationToken: cancellationToken);

        if (stream == null)
            return Stream.Null;

        var response = httpContextAccessor.HttpContext?.Response;
        if (response != null && !response.HasStarted)
            response.Headers["X-Storage-Backend"] = "sharepoint-graph";

        return stream;
    }

    public async Task<SharePointWebhookSubscriptionInfo> EnsureWebhookSubscriptionAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsWebhookConfigured())
            throw new InvalidOperationException("SharePoint webhook is not enabled or notification URL is invalid.");

        var graphClient = CreateGraphClient();
        var driveId = await ResolveTargetDriveIdAsync(graphClient, cancellationToken);
        var resource = $"drives/{driveId}/root";
        var notificationUrl = _config.WebhookNotificationUrl!.Trim();
        var normalizedNotificationUrl = notificationUrl.TrimEnd('/');

        // SharePoint drive root subscriptions have a hard Microsoft Graph ceiling of 4,230 minutes (~70.5 hours).
        var lifetimeHours = Math.Clamp(_config.WebhookSubscriptionLifetimeHours, 1, 70);
        var renewBeforeHours = Math.Clamp(_config.WebhookRenewBeforeExpiryHours, 1, lifetimeHours);
        var targetExpiry = DateTimeOffset.UtcNow.AddHours(lifetimeHours);

        var existing = await FindExistingSubscriptionAsync(
            graphClient,
            resource,
            normalizedNotificationUrl,
            cancellationToken);

        if (existing != null && !string.IsNullOrWhiteSpace(existing.Id))
        {
            if (existing.ExpirationDateTime.HasValue
                && existing.ExpirationDateTime.Value > DateTimeOffset.UtcNow.AddHours(renewBeforeHours))
            {
                return new SharePointWebhookSubscriptionInfo(
                    SubscriptionId: existing.Id,
                    Resource: existing.Resource ?? resource,
                    NotificationUrl: existing.NotificationUrl ?? notificationUrl,
                    ExpirationDateTimeUtc: existing.ExpirationDateTime,
                    CreatedNew: false,
                    Renewed: false);
            }

            try
            {
                var renewed = await graphClient.Subscriptions[existing.Id].PatchAsync(
                    new Subscription { ExpirationDateTime = targetExpiry },
                    cancellationToken: cancellationToken);

                return new SharePointWebhookSubscriptionInfo(
                    SubscriptionId: renewed?.Id ?? existing.Id,
                    Resource: renewed?.Resource ?? existing.Resource ?? resource,
                    NotificationUrl: renewed?.NotificationUrl ?? existing.NotificationUrl ?? notificationUrl,
                    ExpirationDateTimeUtc: renewed?.ExpirationDateTime ?? targetExpiry,
                    CreatedNew: false,
                    Renewed: true);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to renew SharePoint webhook subscription {SubscriptionId}; creating a new subscription.",
                    existing.Id);
            }
        }

        var clientState = string.IsNullOrWhiteSpace(_config.WebhookClientState)
            ? null
            : _config.WebhookClientState.Trim();
        if (clientState is { Length: > 128 })
            throw new InvalidOperationException("SharePointSync:WebhookClientState must not exceed 128 characters.");

        Subscription? created;
        try
        {
            created = await graphClient.Subscriptions.PostAsync(
                new Subscription
                {
                    ChangeType = "updated",
                    NotificationUrl = notificationUrl,
                    LifecycleNotificationUrl = notificationUrl,
                    Resource = resource,
                    ExpirationDateTime = targetExpiry,
                    ClientState = clientState
                },
                cancellationToken: cancellationToken);
        }
        catch (ODataError odataError) when (!string.IsNullOrWhiteSpace(odataError.Error?.Message))
        {
            throw new InvalidOperationException(
                $"Microsoft Graph subscription error ({odataError.Error.Code ?? "ODataError"}): {odataError.Error.Message}",
                odataError);
        }

        if (created == null)
            throw new InvalidOperationException("Microsoft Graph returned an empty subscription response.");

        return new SharePointWebhookSubscriptionInfo(
            SubscriptionId: created.Id ?? string.Empty,
            Resource: created.Resource ?? resource,
            NotificationUrl: created.NotificationUrl ?? notificationUrl,
            ExpirationDateTimeUtc: created.ExpirationDateTime ?? targetExpiry,
            CreatedNew: true,
            Renewed: false);
    }

    private static async Task<Subscription?> FindExistingSubscriptionAsync(
        GraphServiceClient graphClient,
        string expectedResource,
        string normalizedNotificationUrl,
        CancellationToken cancellationToken)
    {
        var page = await graphClient.Subscriptions.GetAsync(cancellationToken: cancellationToken);
        while (page != null)
        {
            if (page.Value != null)
            {
                foreach (var sub in page.Value)
                {
                    var subResource = sub.Resource?.Trim().TrimStart('/');
                    var subUrl = sub.NotificationUrl?.Trim().TrimEnd('/');
                    if (string.Equals(subResource, expectedResource, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(subUrl, normalizedNotificationUrl, StringComparison.OrdinalIgnoreCase))
                    {
                        return sub;
                    }
                }
            }

            page = !string.IsNullOrWhiteSpace(page.OdataNextLink)
                ? await graphClient.Subscriptions.WithUrl(page.OdataNextLink).GetAsync(cancellationToken: cancellationToken)
                : null;
        }

        return null;
    }

    private static string? FirstNonEmpty(string? primary, string? fallback) =>
        !string.IsNullOrWhiteSpace(primary) ? primary.Trim() : (string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim());
}
