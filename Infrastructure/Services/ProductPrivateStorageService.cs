using Application.Common.Configs;
using Application.Interfaces.Services;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

// Private product documents never enter the public web root or the public Azure container.
public sealed class ProductPrivateStorageService(
    IOptions<AppConfig> options,
    IOptions<AzureConfig> azureOptions,
    IHttpContextAccessor httpContextAccessor) : IStorageService, IProductDocumentStorageService
{
    private const string KeyPrefix = "product-private/";
    private const string CompanyKeyPrefix = "document-private/";
    private const string DefaultContainerName = "product-documents-private";
    private const string DefaultCompanyContainerName = "company-documents-private";
    private const int DownloadSasLifetimeMinutes = 120;
    private const int InternalCopySasLifetimeMinutes = 10;

    private readonly BlobServiceClient? _blobServiceClient =
        !string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.ConnectionString)
            ? new BlobServiceClient(azureOptions.Value.BlobStorage.ConnectionString)
            : null;

    private readonly string _containerName =
        string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.ProductDocumentsContainerName)
            ? DefaultContainerName
            : azureOptions.Value.BlobStorage.ProductDocumentsContainerName.Trim();

    private readonly string _companyContainerName =
        string.IsNullOrWhiteSpace(azureOptions.Value?.BlobStorage?.CompanyDocumentsContainerName)
            ? DefaultCompanyContainerName
            : azureOptions.Value.BlobStorage.CompanyDocumentsContainerName.Trim();

    private volatile bool _containerReady;

    public StorageTypeEnum StorageType => StorageTypeEnum.ProductPrivate;

    private string Root => Path.GetFullPath(
        string.IsNullOrWhiteSpace(options.Value.ProductDocumentsPath)
            ? Path.Combine(AppContext.BaseDirectory, "product-documents")
            : options.Value.ProductDocumentsPath.Trim());

    private string CompanyDocumentsRoot => Path.GetFullPath(
        string.IsNullOrWhiteSpace(options.Value.CompanyDocumentsPath)
            ? Path.Combine(AppContext.BaseDirectory, "company-documents")
            : options.Value.CompanyDocumentsPath.Trim());

    public string GetFileUrl(string filePath) =>
        throw new InvalidOperationException("Private product documents have no public storage URL.");

    private static string ExtractBlobName(string key)
    {
        if (!key.StartsWith(KeyPrefix, StringComparison.Ordinal) || !Guid.TryParseExact(key[KeyPrefix.Length..], "N", out _))
            throw new InvalidOperationException("Invalid private product document key.");
        return key[KeyPrefix.Length..];
    }

    private static string? TryExtractCompanyBlobName(string key)
    {
        if (string.IsNullOrWhiteSpace(key)
            || !key.StartsWith(CompanyKeyPrefix, StringComparison.Ordinal)
            || !Guid.TryParseExact(key[CompanyKeyPrefix.Length..], "N", out _))
            return null;

        return key[CompanyKeyPrefix.Length..];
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
                HttpHeaders = new BlobHttpHeaders { ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType },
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
                return await blobClient.OpenReadAsync(cancellationToken: cancellationToken);
        }

        var localPath = Path.Combine(Root, blobName);
        return File.Exists(localPath)
            ? new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true)
            : Stream.Null;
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

    public async Task<string?> CopyFromCompanyDocumentAsync(
        string companyDocumentStorageKey,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken = default)
    {
        var sourceBlobName = TryExtractCompanyBlobName(companyDocumentStorageKey);
        if (sourceBlobName == null)
            return null;

        if (_blobServiceClient != null)
        {
            var sourceContainer = _blobServiceClient.GetBlobContainerClient(_companyContainerName);
            var sourceBlob = sourceContainer.GetBlobClient(sourceBlobName);
            if (await sourceBlob.ExistsAsync(cancellationToken))
            {
                var destKey = KeyPrefix + Guid.NewGuid().ToString("N");
                var destBlobName = ExtractBlobName(destKey);
                var destContainer = await GetContainerClientAsync(cancellationToken);
                var destBlob = destContainer.GetBlobClient(destBlobName);

                var copySourceUri = sourceBlob.Uri;
                if (sourceBlob.CanGenerateSasUri)
                {
                    var now = DateTimeOffset.UtcNow;
                    var sasBuilder = new BlobSasBuilder
                    {
                        BlobContainerName = _companyContainerName,
                        BlobName = sourceBlobName,
                        Resource = "b",
                        StartsOn = now.AddMinutes(-2),
                        ExpiresOn = now.AddMinutes(InternalCopySasLifetimeMinutes)
                    };
                    sasBuilder.SetPermissions(BlobSasPermissions.Read);
                    copySourceUri = sourceBlob.GenerateSasUri(sasBuilder);
                }

                var copyOperation = await destBlob.StartCopyFromUriAsync(copySourceUri, cancellationToken: cancellationToken);
                await copyOperation.WaitForCompletionAsync(cancellationToken);
                SetStorageHeader($"azure-blob-copy:{_containerName}");
                return destKey;
            }
        }

        var localSourcePath = Path.Combine(CompanyDocumentsRoot, sourceBlobName);
        if (!File.Exists(localSourcePath))
            return null;

        await using var sourceStream = new FileStream(localSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return await UploadFileAsync(
            sourceStream,
            fileName,
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            cancellationToken);
    }

    public async Task<string?> CreateReadDownloadSasUrlAsync(
        string productStorageKey,
        string fileName,
        string? contentType,
        bool asAttachment = true,
        CancellationToken cancellationToken = default)
    {
        if (_blobServiceClient == null)
            return null;

        string blobName;
        try
        {
            blobName = ExtractBlobName(productStorageKey);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var container = _blobServiceClient.GetBlobContainerClient(_containerName);
        if (!container.CanGenerateSasUri)
            return null;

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

    public Task DeleteBlobAsync(string productStorageKey, CancellationToken cancellationToken = default) =>
        DeleteFileAsync(productStorageKey, cancellationToken);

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
