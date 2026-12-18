using Application.Common.Configs;
using Application.Common.Constants;
using Application.Interfaces.Services;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class LocalStorageService(
    ILogger<LocalStorageService> logger,
    IOptions<AppConfig> appConfig,
    IDateTimeService dateTimeService,
    IHelperService helperService
) : IStorageService
{
    private readonly AppConfig _appConfig = appConfig.Value;
    public StorageTypeEnum StorageType => StorageTypeEnum.Local;

    public string GetFileUrl(string filePath)
    {
        return Path.Combine(_appConfig.DataFolderPath, filePath);
    }

    public Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFileUrl(filePath);
        if (!File.Exists(fullPath)) return Task.FromResult(Stream.Null);

        try
        {
            Stream stream = File.OpenRead(fullPath);
            return Task.FromResult(stream);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot open file {filePath}", filePath);
            return Task.FromResult(Stream.Null);
        }
    }

    public async Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = await GetFileStreamAsync(filePath, cancellationToken);
        if (stream == Stream.Null) return string.Empty;

        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        if (memoryStream.Length == 0) return string.Empty;
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    public async Task<string> UploadFileAsync(
        Stream fileStream, string fileName, string contentType,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var utcNow = dateTimeService.UtcNow;

            var relativePath = Path.Combine(
                AppConstants.StoragePathName,
                $"{utcNow:yyyy}", $"{utcNow:MM}",
                $"{helperService.GetRandomString()}_{fileName}"
            );
            var fullPath = Path.Combine(_appConfig.DataFolderPath, relativePath);

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            if (fileStream is { CanSeek: true, Position: > 0 }) fileStream.Position = 0;

            await using var fileParams = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            await fileStream.CopyToAsync(fileParams, cancellationToken);

            return relativePath.Replace("\\", "/");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot save file locally. FileName: {fileName}", fileName);
            throw;
        }
    }

    public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFileUrl(filePath);

        if (!File.Exists(fullPath)) return Task.CompletedTask;

        try
        {
            File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot delete local file {filePath}", filePath);
            throw;
        }

        return Task.CompletedTask;
    }
}

public class ExternalStorageService(
    ILogger<ExternalStorageService> logger,
    IOptions<AppConfig> appConfig,
    IHttpClientFactory httpClientFactory,
    IWebHostEnvironment webHostEnvironment,
    IHttpContextAccessor httpContextAccessor,
    IDateTimeService dateTimeService,
    IHelperService helperService
) : IStorageService
{
    private readonly AppConfig _appConfig = appConfig.Value;
    public StorageTypeEnum StorageType => StorageTypeEnum.External;

    public string GetFileUrl(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;

        if (filePath.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return filePath;

        string baseUrl;
        var request = httpContextAccessor.HttpContext?.Request;

        if (request != null)
            baseUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
        else
            baseUrl = _appConfig.SelfUrl?.TrimEnd('/') ?? string.Empty;

        var relativePath = filePath.TrimStart('/');

        return string.IsNullOrWhiteSpace(baseUrl) ? relativePath : $"{baseUrl}/{relativePath}";
    }

    public async Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (filePath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                var client = httpClientFactory.CreateClient();
                return await client.GetStreamAsync(filePath, cancellationToken);
            }

            var fullPath = GetPhysicalPath(filePath);
            return File.Exists(fullPath) ? File.OpenRead(fullPath) : Stream.Null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot get file stream {filePath}", filePath);
            return Stream.Null;
        }
    }

    public async Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = await GetFileStreamAsync(filePath, cancellationToken);
        if (stream == Stream.Null) return string.Empty;

        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        if (memoryStream.Length == 0) return string.Empty;
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    public async Task<string> UploadFileAsync(
        Stream fileStream, string fileName, string contentType,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var utcNow = dateTimeService.UtcNow;

            var relativePath = Path.Combine(
                AppConstants.StoragePathName,
                $"{utcNow:yyyy}", $"{utcNow:MM}",
                $"{helperService.GetRandomString()}_{fileName}"
            );

            var fullPath = GetPhysicalPath(relativePath);

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            if (fileStream is { CanSeek: true, Position: > 0 }) fileStream.Position = 0;

            await using var fileParams = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            await fileStream.CopyToAsync(fileParams, cancellationToken);

            return relativePath.Replace("\\", "/");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot upload external file to wwwroot. FileName: {fileName}", fileName);
            throw;
        }
    }

    public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || filePath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

        var fullPath = GetPhysicalPath(filePath);

        if (!File.Exists(fullPath)) return Task.CompletedTask;

        try
        {
            File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot delete file in wwwroot {filePath}", filePath);
            throw;
        }

        return Task.CompletedTask;
    }

    private string GetPhysicalPath(string relativePath)
    {
        var webRoot = webHostEnvironment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot)) webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        return Path.Combine(webRoot, relativePath);
    }
}

public class AzureBlobStorageService(
    ILogger<AzureBlobStorageService> logger,
    IDateTimeService dateTimeService,
    IHelperService helperService,
    IOptions<AzureConfig> azureConfigOptions
) : IStorageService
{
    private readonly AzureConfig? _azureConfig = azureConfigOptions.Value;

    private readonly BlobServiceClient? _blobServiceClient =
        !string.IsNullOrWhiteSpace(azureConfigOptions.Value?.BlobStorage?.ConnectionString)
            ? new BlobServiceClient(azureConfigOptions.Value.BlobStorage.ConnectionString)
            : null;
    // private readonly BlobServiceClient _blobServiceClient = new(azureConfigOptions.Value.BlobStorage.ConnectionString);
    public StorageTypeEnum StorageType => StorageTypeEnum.Azure;

    public string GetFileUrl(string filePath)
    {
        if (_blobServiceClient == null)
            return string.Empty;
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(AppConstants.StoragePathName);
            var blobClient = containerClient.GetBlobClient(filePath);

            if (!blobClient.CanGenerateSasUri) return blobClient.Uri.AbsoluteUri;

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = AppConstants.StoragePathName,
                BlobName = filePath,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddHours(56)
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            return blobClient.GenerateSasUri(sasBuilder).AbsoluteUri;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot get Azure Blob file url {filePath}", filePath);
            return string.Empty;
        }
    }

    public async Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (_blobServiceClient == null) return Stream.Null;
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(AppConstants.StoragePathName);
            var blobClient = containerClient.GetBlobClient(filePath);

            if (!await blobClient.ExistsAsync(cancellationToken)) return Stream.Null;

            var response = await blobClient.DownloadAsync(cancellationToken);
            return response.Value.Content;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot get Azure Blob file stream {filePath}", filePath);
            return Stream.Null;
        }
    }

    public async Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = await GetFileStreamAsync(filePath, cancellationToken);
        if (stream == Stream.Null) return string.Empty;

        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        if (memoryStream.Length == 0) return string.Empty;
        return Convert.ToBase64String(memoryStream.ToArray());
    }

    public async Task<string> UploadFileAsync(
        Stream fileStream, string fileName, string contentType,
        CancellationToken cancellationToken = default
    )
    {
        if (_blobServiceClient == null) throw new InvalidOperationException("Azure Blob Service Client is not initialized.");
        try
        {
            var utcNow = dateTimeService.UtcNow;
            var blobName = $"{utcNow:yyyy}/{utcNow:MM}/{helperService.GetRandomString()}_{fileName}";

            var containerClient = _blobServiceClient.GetBlobContainerClient(AppConstants.StoragePathName);
            await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var blobClient = containerClient.GetBlobClient(blobName);

            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
                TransferOptions = new StorageTransferOptions
                {
                    InitialTransferSize = 1 * 1024 * 1024,
                    MaximumTransferSize = 1 * 1024 * 1024,
                    MaximumConcurrency = 4
                }
            };

            if (fileStream.CanSeek) fileStream.Position = 0;
            await blobClient.UploadAsync(fileStream, uploadOptions, cancellationToken);

            return blobName;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot upload file to Azure Blob. FileName: {fileName}", fileName);
            throw;
        }
    }

    public async Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (_blobServiceClient == null) return;
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(AppConstants.StoragePathName);
            var blobClient = containerClient.GetBlobClient(filePath);
            await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot delete file from Azure Blob. Path: {filePath}", filePath);
            throw;
        }
    }
}
