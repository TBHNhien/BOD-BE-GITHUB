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

    public async Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default)
    {
        var graphClient = CreateGraphClient();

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

        var driveId = targetDrive.Id;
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

    private static string? FirstNonEmpty(string? primary, string? fallback) =>
        !string.IsNullOrWhiteSpace(primary) ? primary.Trim() : (string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim());
}
