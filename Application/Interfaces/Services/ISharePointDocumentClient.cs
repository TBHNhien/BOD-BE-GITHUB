namespace Application.Interfaces.Services;

public sealed record SharePointFolderNode(
    string ItemId,
    string? ParentItemId,
    string Name,
    string? WebUrl,
    DateTime? LastModifiedUtc);

public sealed record SharePointFileNode(
    string DriveId,
    string ItemId,
    string? ParentItemId,
    string Name,
    string? ETag,
    long Size,
    string? ContentType,
    string? WebUrl,
    DateTime? LastModifiedUtc);

public sealed record SharePointLibrarySnapshot(
    string DriveId,
    List<SharePointFolderNode> Folders,
    List<SharePointFileNode> Files,
    int SkippedUnsupportedFiles = 0);

public sealed record SharePointWebhookSubscriptionInfo(
    string SubscriptionId,
    string Resource,
    string NotificationUrl,
    DateTimeOffset? ExpirationDateTimeUtc,
    bool CreatedNew,
    bool Renewed);

public sealed record SharePointTargetLocation(
    string SiteHostname,
    string SitePath,
    string DriveName,
    string? RootFolderPath,
    string Source,
    string? SharePointUrl,
    DateTime? UpdatedAt,
    ulong? UpdatedByUserId);

public sealed record SharePointTargetValidationResult(
    string SiteId,
    string DriveId,
    string RootItemId,
    string? RootFolderWebUrl);

public sealed record SharePointResolvedSharingTarget(
    string SharePointUrl,
    string SiteHostname,
    string SitePath,
    string DriveName,
    string? RootFolderPath,
    string SiteId,
    string DriveId,
    string RootItemId);

public sealed record SharePointPreviewInfo(
    string? GetUrl,
    string? PostUrl,
    string? PostParameters);

public interface ISharePointDocumentClient
{
    bool IsConfigured();
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);
    Task<bool> IsUserEnabledAsync(CancellationToken cancellationToken = default);
    void InvalidateUserEnabledCache();
    bool IsWebhookConfigured();
    Task<bool> IsWebhookConfiguredAsync(CancellationToken cancellationToken = default);
    Task<SharePointTargetLocation?> GetEffectiveTargetAsync(CancellationToken cancellationToken = default);
    Task<SharePointResolvedSharingTarget> ResolveSharingUrlAsync(
        string sharingUrl,
        string? allowedHostname,
        CancellationToken cancellationToken = default);
    Task<SharePointTargetValidationResult> ValidateTargetAsync(
        string siteHostname,
        string sitePath,
        string driveName,
        string? rootFolderPath,
        CancellationToken cancellationToken = default);
    Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default);
    Task<Stream> OpenFileStreamAsync(string driveId, string itemId, CancellationToken cancellationToken = default);
    Task<SharePointPreviewInfo?> CreatePreviewLinkAsync(string driveId, string itemId, CancellationToken cancellationToken = default);
    Task<string?> GetDownloadUrlAsync(string driveId, string itemId, CancellationToken cancellationToken = default);
    Task<SharePointWebhookSubscriptionInfo> EnsureWebhookSubscriptionAsync(CancellationToken cancellationToken = default);
    Task<int> DeleteWebhookSubscriptionsAsync(CancellationToken cancellationToken = default);
}
