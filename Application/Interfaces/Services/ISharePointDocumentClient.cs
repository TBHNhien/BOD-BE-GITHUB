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

public interface ISharePointDocumentClient
{
    bool IsConfigured();
    Task<SharePointLibrarySnapshot> FetchLibrarySnapshotAsync(CancellationToken cancellationToken = default);
    Task<Stream> OpenFileStreamAsync(string driveId, string itemId, CancellationToken cancellationToken = default);
}
