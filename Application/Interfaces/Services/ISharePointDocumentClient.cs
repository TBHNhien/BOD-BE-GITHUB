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
    List<SharePointFileNode> Files);

public sealed record SharePointWebhookSubscriptionInfo(
    string SubscriptionId,
    string Resource,
    string NotificationUrl,
    DateTimeOffset? ExpirationDateTimeUtc,
    bool CreatedNew,
    bool Renewed);

public interface ISharePointDocumentClient
{
    bool IsConfigured();
    bool IsWebhookConfigured();
    Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default);
    Task<Stream> OpenFileStreamAsync(string driveId, string itemId, CancellationToken cancellationToken = default);
    Task<SharePointWebhookSubscriptionInfo> EnsureWebhookSubscriptionAsync(CancellationToken cancellationToken = default);
}
