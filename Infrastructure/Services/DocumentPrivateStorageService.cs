using Application.Common.Configs;
using Application.Interfaces.Services;
using Azure;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

// Private company documents never enter the public web root or the public Azure container.
public sealed class DocumentPrivateStorageService(
    IOptions<AppConfig> options,
    IOptions<AzureConfig> azureOptions,
    IHttpContextAccessor httpContextAccessor) : IStorageService, IDocumentDirectUploadService
{
    private const string KeyPrefix = "document-private/";
    private const string DefaultContainerName = "company-documents-private";
    private const int UploadSasLifetimeMinutes = 120;
    private const int DownloadSasLifetimeMinutes = 120;
    private const int HeaderInspectBytes = 8192;

    private readonly BlobServiceClient? _blobServiceClient =
        !string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.ConnectionString)
            ? new BlobServiceClient(azureOptions.Value.BlobStorage.ConnectionString)
            : null;

    private readonly string _containerName =
        string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.CompanyDocumentsContainerName)
            ? DefaultContainerName
            : azureOptions.Value.BlobStorage.CompanyDocumentsContainerName.Trim();

    private volatile bool _containerReady;

    public StorageTypeEnum StorageType => StorageTypeEnum.DocumentPrivate;

    public bool IsDirectUploadSupported =>
        _blobServiceClient != null
        && _blobServiceClient.GetBlobContainerClient(_containerName).CanGenerateSasUri;

    private string Root => Path.GetFullPath(
        string.IsNullOrWhiteSpace(options.Value.CompanyDocumentsPath)
            ? Path.Combine(AppContext.BaseDirectory, "company-documents")
            : options.Value.CompanyDocumentsPath.Trim());

    public string GetFileUrl(string filePath) =>
        throw new InvalidOperationException("Private company documents have no public storage URL.");

    private static string ExtractBlobName(string key)
    {
        if (!key.StartsWith(KeyPrefix, StringComparison.Ordinal) || !Guid.TryParseExact(key[KeyPrefix.Length..], "N", out _))
            throw new InvalidOperationException("Invalid private company document key.");

        return key[KeyPrefix.Length..];
    }

    private string ResolveLocalPath(string key) => Path.Combine(Root, ExtractBlobName(key));

    private async Task<BlobContainerClient> GetContainerClientAsync(CancellationToken cancellationToken)
    {
        var container = _blobServiceClient!.GetBlobContainerClient(_containerName);
        if (!_containerReady)
        {
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
            _containerReady = true;
        }
        return container;
    }

    public async Task<string> UploadFileAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var key = KeyPrefix + Guid.NewGuid().ToString("N");
        var blobName = ExtractBlobName(key);

        if (_blobServiceClient != null)
        {
            var container = await GetContainerClientAsync(cancellationToken);
            var blobClient = container.GetBlobClient(blobName);
            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType
                },
                TransferOptions = new StorageTransferOptions
                {
                    InitialTransferSize = 1 * 1024 * 1024,
                    MaximumTransferSize = 1 * 1024 * 1024,
                    MaximumConcurrency = 4
                }
            };
            if (stream.CanSeek) stream.Position = 0;
            await blobClient.UploadAsync(stream, uploadOptions, cancellationToken);
            SetStorageHeader($"azure-blob:{_containerName}");
            return key;
        }

        Directory.CreateDirectory(Root);
        var targetPath = ResolveLocalPath(key);
        try
        {
            await using var target = new FileStream(targetPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            if (stream.CanSeek) stream.Position = 0;
            await stream.CopyToAsync(target, cancellationToken);
        }
        catch
        {
            TryDeletePhysicalFile(targetPath);
            throw;
        }

        SetStorageHeader("local-fallback");
        return key;
    }

    private void SetStorageHeader(string value)
    {
        var response = httpContextAccessor.HttpContext?.Response;
        if (response != null && !response.HasStarted)
            response.Headers["X-Storage-Backend"] = value;
    }

    public async Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var blobName = ExtractBlobName(filePath);

        if (_blobServiceClient != null)
        {
            var container = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = container.GetBlobClient(blobName);
            if (await blobClient.ExistsAsync(cancellationToken))
            {
                SetStorageHeader($"azure-blob:{_containerName}");
                return await blobClient.OpenReadAsync(cancellationToken: cancellationToken);
            }
        }

        var localPath = Path.Combine(Root, blobName);
        if (File.Exists(localPath))
        {
            SetStorageHeader("local-fallback");
            return new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        }

        return Stream.Null;
    }

    public async Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = await GetFileStreamAsync(filePath, cancellationToken);
        if (stream == Stream.Null) return string.Empty;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        return Convert.ToBase64String(buffer.ToArray());
    }

    public async Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var blobName = ExtractBlobName(filePath);

        if (_blobServiceClient != null)
        {
            var container = _blobServiceClient.GetBlobContainerClient(_containerName);
            var blobClient = container.GetBlobClient(blobName);
            await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken);
        }

        var localPath = Path.Combine(Root, blobName);
        if (File.Exists(localPath)) File.Delete(localPath);
    }

    public async Task<DocumentUploadSasInfo> CreateUploadSasAsync(
        string fileName,
        string contentType,
        long fileSize,
        CancellationToken cancellationToken = default)
    {
        if (!IsDirectUploadSupported)
            throw new InvalidOperationException("Azure Blob Storage direct upload is not configured.");

        var key = KeyPrefix + Guid.NewGuid().ToString("N");
        var blobName = ExtractBlobName(key);
        var container = await GetContainerClientAsync(cancellationToken);
        var blobClient = container.GetBlobClient(blobName);

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(UploadSasLifetimeMinutes);
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _containerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = now.AddMinutes(-2),
            ExpiresOn = expiresAt
        };
        sasBuilder.SetPermissions(BlobSasPermissions.Write | BlobSasPermissions.Create);

        var sasUri = blobClient.GenerateSasUri(sasBuilder);
        var resolvedContentType = string.IsNullOrWhiteSpace(contentType)
            ? "application/octet-stream"
            : contentType.Trim();

        return new DocumentUploadSasInfo(
            StorageKey: key,
            UploadUrl: sasUri.AbsoluteUri,
            ExpiresAtUtc: expiresAt.UtcDateTime,
            RequiredHeaders: new Dictionary<string, string>
            {
                ["x-ms-blob-type"] = "BlockBlob",
                ["Content-Type"] = resolvedContentType
            });
    }

    public async Task<DocumentUploadedBlobInfo?> VerifyUploadedBlobAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        if (_blobServiceClient == null)
            return null;

        string blobName;
        try
        {
            blobName = ExtractBlobName(storageKey);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var container = _blobServiceClient.GetBlobContainerClient(_containerName);
        var blobClient = container.GetBlobClient(blobName);

        try
        {
            var propertiesResponse = await blobClient.GetPropertiesAsync(cancellationToken: cancellationToken);
            var properties = propertiesResponse.Value;
            var size = properties.ContentLength;
            if (size <= 0)
            {
                return new DocumentUploadedBlobInfo(storageKey, 0, properties.ContentType, []);
            }

            var bytesToRead = Math.Min(size, HeaderInspectBytes);
            var downloadResponse = await blobClient.DownloadStreamingAsync(
                new BlobDownloadOptions { Range = new HttpRange(0, bytesToRead) },
                cancellationToken);

            await using var stream = downloadResponse.Value.Content;
            using var ms = new MemoryStream((int)bytesToRead);
            await stream.CopyToAsync(ms, cancellationToken);

            return new DocumentUploadedBlobInfo(
                StorageKey: storageKey,
                Size: size,
                ContentType: properties.ContentType,
                HeaderBytes: ms.ToArray());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public Task DeleteBlobAsync(string storageKey, CancellationToken cancellationToken = default) =>
        DeleteFileAsync(storageKey, cancellationToken);

    public async Task<string?> CreateReadDownloadSasUrlAsync(
        string storageKey,
        string fileName,
        string? contentType,
        bool asAttachment = true,
        CancellationToken cancellationToken = default)
    {
        if (!IsDirectUploadSupported)
            return null;

        string blobName;
        try
        {
            blobName = ExtractBlobName(storageKey);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var container = _blobServiceClient!.GetBlobContainerClient(_containerName);
        var blobClient = container.GetBlobClient(blobName);
        if (!await blobClient.ExistsAsync(cancellationToken))
            return null;

        var safeFileName = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? blobName : fileName.Trim());
        var asciiFallback = string.Concat(safeFileName.Select(c => c is >= ' ' and <= '~' and not '"' and not '\\' ? c : '_'));
        if (string.IsNullOrWhiteSpace(asciiFallback))
            asciiFallback = "document";

        var dispositionType = asAttachment ? "attachment" : "inline";
        var now = DateTimeOffset.UtcNow;
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = _containerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = now.AddMinutes(-2),
            ExpiresOn = now.AddMinutes(DownloadSasLifetimeMinutes),
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
            ContentDisposition = $"{dispositionType}; filename=\"{asciiFallback}\"; filename*=UTF-8''{Uri.EscapeDataString(safeFileName)}"
        };
        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        SetStorageHeader($"azure-blob-sas:{_containerName}");
        return blobClient.GenerateSasUri(sasBuilder).AbsoluteUri;
    }

    private static void TryDeletePhysicalFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Preserve the original upload exception if cleanup also fails.
        }
    }
}
