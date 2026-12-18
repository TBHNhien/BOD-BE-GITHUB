using Application.Common.Configs;
using Application.Interfaces.Services;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

// Private company documents never enter the public web root or the public Azure container.
public sealed class DocumentPrivateStorageService(
    IOptions<AppConfig> options,
    IOptions<AzureConfig> azureOptions,
    IHttpContextAccessor httpContextAccessor) : IStorageService
{
    private const string KeyPrefix = "document-private/";
    private const string DefaultContainerName = "company-documents-private";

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
