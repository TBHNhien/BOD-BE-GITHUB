using Application.Common.Configs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Azure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using Microsoft.Graph.Drives.Item.Items.Item.Preview;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;

namespace Infrastructure.Services;

public sealed class SharePointDocumentClient(
    IOptions<SharePointSyncConfig> options,
    IConfiguration configuration,
    ISharePointSyncSettingRepository syncSettingRepository,
    IMemoryCachingService memoryCachingService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<SharePointDocumentClient> logger) : ISharePointDocumentClient
{
    private const string UserEnabledCacheKey = "SharePointSync:UserEnabled";
    private readonly SharePointSyncConfig _config = options.Value;

    public bool IsConfigured()
    {
        return HasCredentials()
            && !string.IsNullOrWhiteSpace(_config.SiteHostname)
            && !string.IsNullOrWhiteSpace(_config.SitePath);
    }

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default)
    {
        if (!HasCredentials())
            return false;

        var target = await GetEffectiveTargetAsync(cancellationToken);
        return target != null;
    }

    public async Task<bool> IsUserEnabledAsync(CancellationToken cancellationToken = default)
    {
        var cached = memoryCachingService.GetData<bool?>(UserEnabledCacheKey);
        if (cached.HasValue)
            return cached.Value;

        var dbSetting = await syncSettingRepository.GetActiveAsync(asNoTracking: true, cancellationToken);
        var isEnabled = dbSetting?.IsEnabled ?? true;
        memoryCachingService.SetData<bool?>(UserEnabledCacheKey, isEnabled);
        return isEnabled;
    }

    public void InvalidateUserEnabledCache()
    {
        memoryCachingService.ClearData(UserEnabledCacheKey);
    }

    public bool IsWebhookConfigured()
    {
        if (!_config.Enabled || !_config.WebhookEnabled || !IsConfigured())
            return false;

        return HasValidWebhookUrl();
    }

    public async Task<bool> IsWebhookConfiguredAsync(CancellationToken cancellationToken = default)
    {
        if (!_config.Enabled || !_config.WebhookEnabled || !HasValidWebhookUrl())
            return false;

        if (!await IsUserEnabledAsync(cancellationToken))
            return false;

        return await IsConfiguredAsync(cancellationToken);
    }

    public async Task<SharePointTargetLocation?> GetEffectiveTargetAsync(CancellationToken cancellationToken = default)
    {
        var dbSetting = await syncSettingRepository.GetActiveAsync(asNoTracking: true, cancellationToken);
        if (dbSetting != null
            && !string.IsNullOrWhiteSpace(dbSetting.SiteHostname)
            && !string.IsNullOrWhiteSpace(dbSetting.SitePath))
        {
            return new SharePointTargetLocation(
                SiteHostname: dbSetting.SiteHostname.Trim(),
                SitePath: dbSetting.SitePath.Trim(),
                DriveName: string.IsNullOrWhiteSpace(dbSetting.DriveName) ? "Documents" : dbSetting.DriveName.Trim(),
                RootFolderPath: string.IsNullOrWhiteSpace(dbSetting.RootFolderPath) ? null : dbSetting.RootFolderPath.Trim().Trim('/'),
                Source: "DATABASE",
                SharePointUrl: dbSetting.SharePointUrl.Trim(),
                UpdatedAt: dbSetting.LastModifiedAt ?? dbSetting.CreatedAt,
                UpdatedByUserId: dbSetting.LastModifierId ?? dbSetting.CreatorId);
        }

        if (string.IsNullOrWhiteSpace(_config.SiteHostname) || string.IsNullOrWhiteSpace(_config.SitePath))
            return null;

        var hostname = _config.SiteHostname.Trim();
        var sitePath = _config.SitePath.Trim();
        var driveName = string.IsNullOrWhiteSpace(_config.DriveName) ? "Documents" : _config.DriveName.Trim();
        var rootFolder = string.IsNullOrWhiteSpace(_config.RootFolderPath) ? null : _config.RootFolderPath.Trim().Trim('/');

        return new SharePointTargetLocation(
            SiteHostname: hostname,
            SitePath: sitePath,
            DriveName: driveName,
            RootFolderPath: rootFolder,
            Source: "DEFAULT_CONFIG",
            SharePointUrl: SharePointUrlParser.BuildDisplayUrl(hostname, sitePath, driveName, rootFolder),
            UpdatedAt: null,
            UpdatedByUserId: null);
    }

    public async Task<SharePointResolvedSharingTarget> ResolveSharingUrlAsync(
        string sharingUrl,
        string? allowedHostname,
        CancellationToken cancellationToken = default)
    {
        var graphClient = CreateGraphClient();
        var shareId = SharePointUrlParser.EncodeSharingUrl(sharingUrl);
        var currentStep = "resolving SharePoint sharing link";

        try
        {
            var driveItem = await graphClient.Shares[shareId].DriveItem.GetAsync(requestConfig =>
            {
                requestConfig.Headers.Add("Prefer", "redeemSharingLinkIfNecessary");
            }, cancellationToken);

            if (driveItem == null || string.IsNullOrWhiteSpace(driveItem.Id))
                throw new InvalidOperationException("Không tìm thấy mục tương ứng với đường dẫn chia sẻ SharePoint.");

            if (driveItem.Folder == null)
                throw new ArgumentException("Link chia sẻ SharePoint đang trỏ tới tệp tin, không phải thư mục. Vui lòng chọn link chia sẻ của thư mục.");

            var driveId = driveItem.ParentReference?.DriveId;
            if (string.IsNullOrWhiteSpace(driveId))
                throw new InvalidOperationException("Không xác định được thư viện tài liệu (DriveId) từ link chia sẻ SharePoint.");

            currentStep = $"resolving SharePoint drive '{driveId}'";
            var drive = await graphClient.Drives[driveId].GetAsync(cancellationToken: cancellationToken);
            var driveName = string.IsNullOrWhiteSpace(drive?.Name) ? "Documents" : drive.Name.Trim();

            var siteId = driveItem.ParentReference?.SiteId ?? string.Empty;
            Uri? webUri = null;
            if (!string.IsNullOrWhiteSpace(driveItem.WebUrl)
                && Uri.TryCreate(driveItem.WebUrl.Trim(), UriKind.Absolute, out var parsedWebUri))
            {
                webUri = parsedWebUri;
            }
            else if (!string.IsNullOrWhiteSpace(siteId))
            {
                currentStep = $"resolving SharePoint site '{siteId}'";
                var site = await graphClient.Sites[siteId].GetAsync(cancellationToken: cancellationToken);
                if (!string.IsNullOrWhiteSpace(site?.WebUrl)
                    && Uri.TryCreate(site.WebUrl.Trim(), UriKind.Absolute, out var parsedSiteUri))
                {
                    webUri = parsedSiteUri;
                }
            }

            if (webUri == null)
                throw new InvalidOperationException("Không xác định được URL đích từ link chia sẻ SharePoint.");

            if (!webUri.Host.EndsWith(".sharepoint.com", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Link chia sẻ không trỏ tới tên miền *.sharepoint.com hợp lệ.");

            if (!string.IsNullOrWhiteSpace(allowedHostname)
                && !string.Equals(webUri.Host, allowedHostname.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Đường dẫn SharePoint phải thuộc tenant '{allowedHostname.Trim()}'.");
            }

            var siteHostname = webUri.Host.Trim();
            var sitePath = SharePointUrlParser.ExtractSitePath(webUri);
            var rootFolderPath = ExtractRootFolderPath(driveItem, allowedHostname);
            var canonicalUrl = !string.IsNullOrWhiteSpace(driveItem.WebUrl)
                ? driveItem.WebUrl.Trim()
                : SharePointUrlParser.BuildDisplayUrl(siteHostname, sitePath, driveName, rootFolderPath);

            return new SharePointResolvedSharingTarget(
                SharePointUrl: canonicalUrl,
                SiteHostname: siteHostname,
                SitePath: sitePath,
                DriveName: driveName,
                RootFolderPath: rootFolderPath,
                SiteId: siteId,
                DriveId: driveId,
                RootItemId: driveItem.Id);
        }
        catch (ODataError odataError)
        {
            var code = odataError.Error?.Code;
            if (string.Equals(code, "itemNotFound", StringComparison.OrdinalIgnoreCase)
                || odataError.ResponseStatusCode == 404)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy thư mục SharePoint từ link chia sẻ (link có thể đã hết hạn hoặc bị thu hồi).",
                    odataError);
            }

            if (string.Equals(code, "accessDenied", StringComparison.OrdinalIgnoreCase)
                || odataError.ResponseStatusCode == 403)
            {
                throw new InvalidOperationException(
                    "Ứng dụng chưa có quyền truy cập vào thư mục SharePoint từ link chia sẻ này.",
                    odataError);
            }

            throw FormatODataException($"Microsoft Graph SharePoint error while {currentStep}", odataError);
        }
    }

    private static string? ExtractRootFolderPath(DriveItem driveItem, string? allowedHostname)
    {
        if (driveItem.Root != null)
            return null;

        var itemName = driveItem.Name?.Trim().Trim('/');
        var parentPath = driveItem.ParentReference?.Path;
        if (!string.IsNullOrWhiteSpace(parentPath))
        {
            var rootMarkerIndex = parentPath.IndexOf("root:", StringComparison.OrdinalIgnoreCase);
            if (rootMarkerIndex >= 0)
            {
                var afterRoot = parentPath[(rootMarkerIndex + "root:".Length)..];
                var decodedParent = Uri.UnescapeDataString(afterRoot).Trim('/');

                if (string.IsNullOrWhiteSpace(itemName))
                    return string.IsNullOrWhiteSpace(decodedParent) ? null : decodedParent;

                return string.IsNullOrWhiteSpace(decodedParent)
                    ? itemName
                    : $"{decodedParent}/{itemName}";
            }
        }

        if (!string.IsNullOrWhiteSpace(driveItem.WebUrl)
            && SharePointUrlParser.TryParse(driveItem.WebUrl, allowedHostname, out var parsedFromWebUrl, out _)
            && parsedFromWebUrl != null)
        {
            return parsedFromWebUrl.RootFolderPath;
        }

        return string.IsNullOrWhiteSpace(itemName) ? null : itemName;
    }

    public async Task<SharePointTargetValidationResult> ValidateTargetAsync(
        string siteHostname,
        string sitePath,
        string driveName,
        string? rootFolderPath,
        CancellationToken cancellationToken = default)
    {
        var graphClient = CreateGraphClient();
        var (siteId, driveId, rootItem) = await ResolveTargetAsync(
            graphClient,
            siteHostname,
            sitePath,
            driveName,
            rootFolderPath,
            cancellationToken);

        return new SharePointTargetValidationResult(
            SiteId: siteId,
            DriveId: driveId,
            RootItemId: rootItem.Id!,
            RootFolderWebUrl: rootItem.WebUrl);
    }

    private bool HasCredentials()
    {
        var (tenantId, clientId, clientSecret) = ResolveCredentials();
        return !string.IsNullOrWhiteSpace(tenantId)
            && !string.IsNullOrWhiteSpace(clientId)
            && !string.IsNullOrWhiteSpace(clientSecret);
    }

    private bool HasValidWebhookUrl() =>
        Uri.TryCreate(_config.WebhookNotificationUrl?.Trim(), UriKind.Absolute, out var uri)
        && string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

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
        var httpClient = GraphClientFactory.Create();
        httpClient.Timeout = TimeSpan.FromSeconds(Math.Clamp(_config.TimeoutSeconds, 10, 600));
        return new GraphServiceClient(httpClient, credential);
    }

    private static async Task<(string SiteId, string DriveId, DriveItem RootItem)> ResolveTargetAsync(
        GraphServiceClient graphClient,
        string siteHostname,
        string sitePath,
        string driveName,
        string? rootFolderPath,
        CancellationToken cancellationToken)
    {
        var currentStep = "resolving SharePoint target";
        try
        {
            var hostname = siteHostname.Trim().TrimEnd('/');
            var normalizedSitePath = sitePath.Trim();
            if (!normalizedSitePath.StartsWith('/'))
                normalizedSitePath = "/" + normalizedSitePath;

            var siteKey = normalizedSitePath == "/" ? hostname : $"{hostname}:{normalizedSitePath}";
            currentStep = $"resolving SharePoint site '{siteKey}'";
            var site = await graphClient.Sites[siteKey].GetAsync(cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException($"SharePoint site '{siteKey}' was not found.");

            if (string.IsNullOrWhiteSpace(site.Id))
                throw new InvalidOperationException($"SharePoint site '{siteKey}' returned an empty site ID.");

            var normalizedDriveName = string.IsNullOrWhiteSpace(driveName) ? "Documents" : driveName.Trim();
            Drive? targetDrive = null;

            currentStep = $"listing drives for SharePoint site '{siteKey}'";
            var drivesResponse = await graphClient.Sites[site.Id].Drives.GetAsync(cancellationToken: cancellationToken);
            targetDrive = drivesResponse?.Value?.FirstOrDefault(d =>
                string.Equals(d.Name, normalizedDriveName, StringComparison.OrdinalIgnoreCase));

            // Only fall back to default site drive when targeting the default "Documents" library.
            if (targetDrive == null && string.Equals(normalizedDriveName, "Documents", StringComparison.OrdinalIgnoreCase))
            {
                currentStep = $"resolving default drive for SharePoint site '{siteKey}'";
                targetDrive = await graphClient.Sites[site.Id].Drive.GetAsync(cancellationToken: cancellationToken);
            }

            if (targetDrive == null || string.IsNullOrWhiteSpace(targetDrive.Id))
                throw new InvalidOperationException($"SharePoint drive '{normalizedDriveName}' was not found on site '{siteKey}'.");

            var driveId = targetDrive.Id;
            DriveItem? rootItem;
            var normalizedRootFolder = rootFolderPath?.Trim().Trim('/');
            if (!string.IsNullOrWhiteSpace(normalizedRootFolder))
            {
                currentStep = $"resolving root folder '{normalizedRootFolder}' in drive '{normalizedDriveName}'";
                rootItem = await graphClient.Drives[driveId].Root.ItemWithPath(normalizedRootFolder)
                    .GetAsync(cancellationToken: cancellationToken);

                if (rootItem != null && rootItem.Folder == null)
                    throw new InvalidOperationException($"SharePoint path '{normalizedRootFolder}' is not a folder.");
            }
            else
            {
                currentStep = $"resolving root of drive '{normalizedDriveName}'";
                rootItem = await graphClient.Drives[driveId].Root.GetAsync(cancellationToken: cancellationToken);
            }

            if (rootItem == null || string.IsNullOrWhiteSpace(rootItem.Id))
                throw new InvalidOperationException("SharePoint root folder could not be resolved.");

            return (site.Id, driveId, rootItem);
        }
        catch (ODataError odataError)
        {
            throw FormatODataException($"Microsoft Graph SharePoint error while {currentStep}", odataError);
        }
    }

    public async Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default)
    {
        var target = await GetEffectiveTargetAsync(cancellationToken)
            ?? throw new InvalidOperationException("SharePointSync site target is not configured.");

        var graphClient = CreateGraphClient();
        var (_, driveId, rootItem) = await ResolveTargetAsync(
            graphClient,
            target.SiteHostname,
            target.SitePath,
            target.DriveName,
            target.RootFolderPath,
            cancellationToken);

        const int maxConcurrency = 4;
        var folders = new List<SharePointFolderNode>();
        var files = new List<SharePointFileNode>();
        var skippedUnsupportedFiles = 0;
        var visitedFolders = new HashSet<string>(StringComparer.Ordinal) { rootItem.Id! };
        var currentLevel = new List<(string ItemId, string? ParentExternalId)> { (rootItem.Id!, null) };
        var gate = new object();

        try
        {
            while (currentLevel.Count > 0)
            {
                var nextLevel = new List<(string ItemId, string? ParentExternalId)>();
                var parallelOptions = new ParallelOptions
                {
                    MaxDegreeOfParallelism = maxConcurrency,
                    CancellationToken = cancellationToken
                };

                await Parallel.ForEachAsync(currentLevel, parallelOptions, async (node, ct) =>
                {
                    var (currentItemId, parentExternalId) = node;
                    var localFolders = new List<SharePointFolderNode>();
                    var localFiles = new List<SharePointFileNode>();
                    var localSkipped = 0;

                    var page = await graphClient.Drives[driveId].Items[currentItemId].Children
                        .GetAsync(cancellationToken: ct);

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
                                    localFolders.Add(new SharePointFolderNode(
                                        ItemId: item.Id,
                                        ParentItemId: parentExternalId,
                                        Name: item.Name.Trim(),
                                        WebUrl: item.WebUrl,
                                        LastModifiedUtc: item.LastModifiedDateTime?.UtcDateTime));
                                }
                                else if (item.File != null)
                                {
                                    var name = item.Name.Trim();
                                    if (name.StartsWith("~$", StringComparison.Ordinal))
                                        continue;

                                    if (!DocumentFileValidation.HasSupportedExtension(name))
                                    {
                                        localSkipped++;
                                        logger.LogInformation("Skipping unsupported SharePoint file extension: {FileName}", name);
                                        continue;
                                    }

                                    var contentType = !string.IsNullOrWhiteSpace(item.File.MimeType)
                                        ? item.File.MimeType
                                        : DocumentFileValidation.GetContentType(name);

                                    localFiles.Add(new SharePointFileNode(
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
                                .GetAsync(cancellationToken: ct)
                            : null;
                    }

                    lock (gate)
                    {
                        foreach (var folder in localFolders)
                        {
                            if (!visitedFolders.Add(folder.ItemId))
                                continue;

                            folders.Add(folder);
                            nextLevel.Add((folder.ItemId, folder.ItemId));
                        }

                        if (localFiles.Count > 0)
                            files.AddRange(localFiles);

                        skippedUnsupportedFiles += localSkipped;
                    }
                });

                currentLevel = nextLevel;
            }
        }
        catch (ODataError odataError)
        {
            throw FormatODataException("Microsoft Graph SharePoint snapshot error", odataError);
        }

        return new SharePointLibrarySnapshot(driveId, folders, files, skippedUnsupportedFiles);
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

    public async Task<SharePointPreviewInfo?> CreatePreviewLinkAsync(
        string driveId,
        string itemId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var graphClient = CreateGraphClient();
            var preview = await graphClient.Drives[driveId].Items[itemId].Preview
                .PostAsync(new PreviewPostRequestBody(), cancellationToken: cancellationToken);

            if (preview == null || string.IsNullOrWhiteSpace(preview.GetUrl))
                return null;

            return new SharePointPreviewInfo(
                GetUrl: preview.GetUrl,
                PostUrl: preview.PostUrl,
                PostParameters: preview.PostParameters);
        }
        catch (ODataError odataError)
        {
            logger.LogWarning(
                odataError,
                "SharePoint preview is unavailable for drive {DriveId} item {ItemId} ({Code}): {Message}",
                driveId,
                itemId,
                odataError.Error?.Code ?? "ODataError",
                odataError.Error?.Message ?? odataError.Message);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "Failed to create SharePoint preview URL for drive {DriveId} item {ItemId}.",
                driveId,
                itemId);
            return null;
        }
    }

    public async Task<string?> GetDownloadUrlAsync(
        string driveId,
        string itemId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var graphClient = CreateGraphClient();
            var item = await graphClient.Drives[driveId].Items[itemId]
                .GetAsync(config =>
                {
                    config.QueryParameters.Select = ["id", "name", "@microsoft.graph.downloadUrl"];
                }, cancellationToken);

            if (item?.AdditionalData != null
                && item.AdditionalData.TryGetValue("@microsoft.graph.downloadUrl", out var rawUrl)
                && rawUrl is string downloadUrl
                && !string.IsNullOrWhiteSpace(downloadUrl))
            {
                return downloadUrl;
            }

            return null;
        }
        catch (ODataError odataError)
        {
            logger.LogWarning(
                odataError,
                "SharePoint direct download URL is unavailable for drive {DriveId} item {ItemId} ({Code}): {Message}",
                driveId,
                itemId,
                odataError.Error?.Code ?? "ODataError",
                odataError.Error?.Message ?? odataError.Message);
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "Failed to get SharePoint direct download URL for drive {DriveId} item {ItemId}.",
                driveId,
                itemId);
            return null;
        }
    }

    public async Task<SharePointWebhookSubscriptionInfo> EnsureWebhookSubscriptionAsync(
        CancellationToken cancellationToken = default)
    {
        if (!await IsWebhookConfiguredAsync(cancellationToken))
            throw new InvalidOperationException("SharePoint webhook is not enabled or notification URL is invalid.");

        var target = await GetEffectiveTargetAsync(cancellationToken)
            ?? throw new InvalidOperationException("SharePointSync site target is not configured.");

        var graphClient = CreateGraphClient();
        var (_, driveId, _) = await ResolveTargetAsync(
            graphClient,
            target.SiteHostname,
            target.SitePath,
            target.DriveName,
            target.RootFolderPath,
            cancellationToken);

        var resource = $"drives/{driveId}/root";
        var notificationUrl = _config.WebhookNotificationUrl!.Trim();
        var normalizedNotificationUrl = notificationUrl.TrimEnd('/');

        // SharePoint drive root subscriptions have a hard Microsoft Graph ceiling of 4,230 minutes (~70.5 hours).
        var lifetimeHours = Math.Clamp(_config.WebhookSubscriptionLifetimeHours, 1, 70);
        var renewBeforeHours = Math.Clamp(_config.WebhookRenewBeforeExpiryHours, 1, lifetimeHours);
        var targetExpiry = DateTimeOffset.UtcNow.AddHours(lifetimeHours);

        var allForUrl = await ListSubscriptionsForUrlAsync(graphClient, normalizedNotificationUrl, cancellationToken);

        // Clean up stale drive subscriptions for this notification URL when the target SharePoint drive has changed.
        foreach (var stale in allForUrl)
        {
            var staleResource = stale.Resource?.Trim().TrimStart('/');
            if (!string.IsNullOrWhiteSpace(stale.Id)
                && !string.Equals(staleResource, resource, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    await graphClient.Subscriptions[stale.Id].DeleteAsync(cancellationToken: cancellationToken);
                    logger.LogInformation(
                        "Deleted stale SharePoint webhook subscription {SubscriptionId} for old resource {OldResource}.",
                        stale.Id,
                        staleResource);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(
                        ex,
                        "Failed to delete stale SharePoint webhook subscription {SubscriptionId} for resource {OldResource}.",
                        stale.Id,
                        staleResource);
                }
            }
        }

        var existing = allForUrl.FirstOrDefault(sub =>
            string.Equals(sub.Resource?.Trim().TrimStart('/'), resource, StringComparison.OrdinalIgnoreCase));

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
        catch (ODataError odataError)
        {
            throw FormatODataException("Microsoft Graph subscription error", odataError);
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

    public async Task<int> DeleteWebhookSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        if (!HasCredentials() || !HasValidWebhookUrl())
            return 0;

        var normalizedNotificationUrl = _config.WebhookNotificationUrl!.Trim().TrimEnd('/');
        var graphClient = CreateGraphClient();
        var subscriptions = await ListSubscriptionsForUrlAsync(graphClient, normalizedNotificationUrl, cancellationToken);

        var deletedCount = 0;
        foreach (var sub in subscriptions)
        {
            if (string.IsNullOrWhiteSpace(sub.Id))
                continue;

            try
            {
                await graphClient.Subscriptions[sub.Id].DeleteAsync(cancellationToken: cancellationToken);
                deletedCount++;
                logger.LogInformation(
                    "Deleted SharePoint webhook subscription {SubscriptionId} for resource {Resource}.",
                    sub.Id,
                    sub.Resource ?? "-");
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to delete SharePoint webhook subscription {SubscriptionId} for resource {Resource}.",
                    sub.Id,
                    sub.Resource ?? "-");
            }
        }

        return deletedCount;
    }

    private static async Task<List<Subscription>> ListSubscriptionsForUrlAsync(
        GraphServiceClient graphClient,
        string normalizedNotificationUrl,
        CancellationToken cancellationToken)
    {
        var matches = new List<Subscription>();
        var page = await graphClient.Subscriptions.GetAsync(cancellationToken: cancellationToken);
        while (page != null)
        {
            if (page.Value != null)
            {
                foreach (var sub in page.Value)
                {
                    var subUrl = sub.NotificationUrl?.Trim().TrimEnd('/');
                    if (string.Equals(subUrl, normalizedNotificationUrl, StringComparison.OrdinalIgnoreCase))
                    {
                        matches.Add(sub);
                    }
                }
            }

            page = !string.IsNullOrWhiteSpace(page.OdataNextLink)
                ? await graphClient.Subscriptions.WithUrl(page.OdataNextLink).GetAsync(cancellationToken: cancellationToken)
                : null;
        }

        return matches;
    }

    private static InvalidOperationException FormatODataException(string prefix, ODataError odataError)
    {
        var code = odataError.Error?.Code ?? "ODataError";
        var message = !string.IsNullOrWhiteSpace(odataError.Error?.Message)
            ? odataError.Error.Message
            : odataError.Message;
        return new InvalidOperationException($"{prefix} ({code}): {message}", odataError);
    }

    private static string? FirstNonEmpty(string? primary, string? fallback) =>
        !string.IsNullOrWhiteSpace(primary) ? primary.Trim() : (string.IsNullOrWhiteSpace(fallback) ? null : fallback.Trim());
}
