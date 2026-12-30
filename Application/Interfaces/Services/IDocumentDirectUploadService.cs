namespace Application.Interfaces.Services;

public sealed record DocumentUploadSasInfo(
    string StorageKey,
    string UploadUrl,
    DateTime ExpiresAtUtc,
    Dictionary<string, string> RequiredHeaders);

public sealed record DocumentUploadedBlobInfo(
    string StorageKey,
    long Size,
    string? ContentType,
    byte[] HeaderBytes);

public interface IDocumentDirectUploadService
{
    bool IsDirectUploadSupported { get; }

    Task<DocumentUploadSasInfo> CreateUploadSasAsync(
        string fileName,
        string contentType,
        long fileSize,
        CancellationToken cancellationToken = default);

    Task<DocumentUploadedBlobInfo?> VerifyUploadedBlobAsync(
        string storageKey,
        CancellationToken cancellationToken = default);

    Task DeleteBlobAsync(
        string storageKey,
        CancellationToken cancellationToken = default);

    Task<string?> CreateReadDownloadSasUrlAsync(
        string storageKey,
        string fileName,
        string? contentType,
        bool asAttachment = true,
        CancellationToken cancellationToken = default);
}
