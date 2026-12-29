using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class FileService(
    ILogger<FileService> logger,
    IEnumerable<IStorageService> storageServices,
    IHttpContextAccessor httpContextAccessor,
    IOptions<Application.Common.Configs.AppConfig> appConfig,
    IOptions<Application.Common.Configs.AzureConfig> azureConfig
) : IFileService
{
    private readonly Dictionary<StorageTypeEnum, IStorageService> _storageMap =
        storageServices.ToDictionary(s => s.StorageType);
    private readonly Application.Common.Configs.AppConfig _appConfig = appConfig.Value;
    private readonly string _azureContainerName =
        string.IsNullOrWhiteSpace(azureConfig.Value?.BlobStorage?.ContainerName)
            ? Application.Common.Constants.AppConstants.StoragePathName
            : azureConfig.Value.BlobStorage.ContainerName.Trim();

    public string GetFileUrl(FileAttachment? file, bool preferThumbnail = true)
    {
        if (file is null) return string.Empty;
        if (file.AccessScope == FileAccessScope.PROJECT_PRIVATE)
            return $"/api/projects/{file.OwnerProjectId}/document-files/{file.Id}/download";
        if (file.AccessScope == FileAccessScope.PRODUCT_PRIVATE)
            return $"/api/products/{file.OwnerProductId}/document-files/{file.Id}/download";
        if (file.AccessScope == FileAccessScope.ACCOUNTING_PRIVATE
            || file.AccessScope == FileAccessScope.DOCUMENT_PRIVATE
            || file.AccessScope == FileAccessScope.AOP_PRIVATE)
            return string.Empty;

        var path = preferThumbnail && !string.IsNullOrWhiteSpace(file.ThumbnailPath)
            ? file.ThumbnailPath
            : file.FilePath;

        var relativePath = $"files/{path.TrimStart('/')}";

        string baseUrl;
        var request = httpContextAccessor.HttpContext?.Request;

        if (request != null)
            baseUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
        else
            baseUrl = _appConfig.SelfUrl?.TrimEnd('/') ?? string.Empty;

        return string.IsNullOrWhiteSpace(baseUrl) ? $"/{relativePath}" : $"{baseUrl}/{relativePath}";
    }

    public async Task<Stream> GetFileStreamAsync(FileAttachment? file, CancellationToken cancellationToken = default)
    {
        return file is null
            ? Stream.Null
            : await GetStorage(file.StorageType).GetFileStreamAsync(file.FilePath, cancellationToken);
    }

    public async Task<string> GetFileBase64Async(FileAttachment? file, CancellationToken cancellationToken = default)
    {
        return file is null
            ? string.Empty
            : await GetStorage(file.StorageType).GetFileBase64Async(file.FilePath, cancellationToken);
    }

    public async Task<FileAttachment> UploadFileAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        StorageTypeEnum storageType,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    )
    {
        var storageService = GetStorage(storageType);

        // 1. Upload File Gốc
        if (fileStream.CanSeek) fileStream.Position = 0;
        var originalFilePath =
            await storageService.UploadFileAsync(fileStream, fileName, contentType, cancellationToken);

        var response = httpContextAccessor.HttpContext?.Response;
        if (response != null && !response.HasStarted && !response.Headers.ContainsKey("X-Storage-Backend"))
        {
            response.Headers["X-Storage-Backend"] = storageType switch
            {
                StorageTypeEnum.Azure => $"azure-blob:{_azureContainerName}",
                StorageTypeEnum.Local => "local-fallback",
                _ => storageType.ToString().ToLowerInvariant()
            };
        }

        // 2. Tạo Thumbnail (Bỏ qua cho các kho tài liệu private vốn không dùng thumbnail)
        string? thumbnailPath = null;
        if (!IsPrivateDocumentStorage(storageType))
        {
            thumbnailPath = await TryGenerateThumbnailInternalAsync(
                fileStream,
                fileName,
                contentType,
                storageService,
                thumbnailWidth,
                thumbnailQuality,
                cancellationToken
            );
        }

        // 3. Lấy kích thước file
        long fileSize = 0;
        try
        {
            if (fileStream.CanSeek) fileSize = fileStream.Length;
        }
        catch
        {
            // ignored
        }

        return new FileAttachment
        {
            FileName = fileName,
            FilePath = originalFilePath,
            ThumbnailPath = thumbnailPath,
            ContentType = contentType,
            Size = fileSize,
            StorageType = storageType
        };
    }

    public async Task DeleteFileAsync(FileAttachment? file, CancellationToken cancellationToken = default)
    {
        if (file is null || string.IsNullOrWhiteSpace(file.FilePath)) return;

        var storageService = GetStorage(file.StorageType);

        // Xóa file gốc
        await storageService.DeleteFileAsync(file.FilePath, cancellationToken);

        // Xóa file thumbnail (nếu có)
        if (!string.IsNullOrWhiteSpace(file.ThumbnailPath))
            await storageService.DeleteFileAsync(file.ThumbnailPath, cancellationToken);
    }

    public async Task GenerateThumbnailAsync(
        List<FileAttachment> files,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    )
    {
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = 4,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(files, parallelOptions, async (file, token) =>
        {
            if (
                !string.IsNullOrWhiteSpace(file.ThumbnailPath) ||
                !IsPotentialImage(file.FileName, file.ContentType ?? string.Empty)
            ) return;

            try
            {
                var storageService = GetStorage(file.StorageType);

                // 1. Tải file gốc về dạng Stream để xử lý
                await using var originalStream =
                    await storageService.GetFileStreamAsync(file.FilePath, token);

                if (originalStream == Stream.Null || originalStream.Length == 0)
                {
                    logger.LogWarning(
                        "Cannot generate thumbnail for {FileName}: File not found in storage.",
                        file.FileName
                    );
                    return;
                }

                // 2. Gọi hàm chung để tạo và upload thumbnail
                var thumbPath = await TryGenerateThumbnailInternalAsync(
                    originalStream,
                    file.FileName,
                    file.ContentType,
                    storageService,
                    thumbnailWidth,
                    thumbnailQuality,
                    token
                );

                // 3. Cập nhật đường dẫn thumbnail vào object (Caller sẽ lo việc SaveChange vào DB)
                if (thumbPath != null) file.ThumbnailPath = thumbPath;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error generating thumbnail for existing file: {FileName}", file.FileName);
            }
        });
    }

    private async Task<string?> TryGenerateThumbnailInternalAsync(
        Stream originalStream,
        string fileName,
        string? contentType,
        IStorageService storageService,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    )
    {
        if (!IsPotentialImage(fileName, contentType ?? string.Empty)) return null;

        try
        {
            // Reset stream để đọc
            if (originalStream.CanSeek) originalStream.Position = 0;

            // Resize và Convert sang WebP
            await using var thumbStream = await CreateWebPThumbnailAsync(
                originalStream,
                thumbnailWidth,
                thumbnailQuality,
                cancellationToken
            );

            if (thumbStream != null)
            {
                var thumbName = $"{Path.GetFileNameWithoutExtension(fileName)}_thumb.webp";

                // Upload Thumbnail
                return await storageService.UploadFileAsync(
                    thumbStream, thumbName, "image/webp", cancellationToken
                );
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Failed to create thumbnail for file: {FileName}. Skipping thumbnail.",
                fileName
            );
        }

        return null;
    }

    private static bool IsPrivateDocumentStorage(StorageTypeEnum storageType) =>
        storageType is StorageTypeEnum.ProjectPrivate
            or StorageTypeEnum.AccountingPrivate
            or StorageTypeEnum.DocumentPrivate
            or StorageTypeEnum.ProductPrivate
            or StorageTypeEnum.AiChatPrivate
            or StorageTypeEnum.AopPrivate;

    private IStorageService GetStorage(StorageTypeEnum storageType)
    {
        return _storageMap.TryGetValue(storageType, out var service)
            ? service
            : throw new NotSupportedException($"Storage type '{storageType}' is not supported.");
    }

    private bool IsPotentialImage(string fileName, string contentType)
    {
        if (
            !string.IsNullOrWhiteSpace(contentType) &&
            contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        )
            return true;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return new[]
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp",
            ".bmp", ".ico", ".tiff", ".tif", ".tga"
        }.Contains(ext);
    }

    private async Task<Stream?> CreateWebPThumbnailAsync(
        Stream originalStream,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    )
    {
        if (originalStream.CanSeek) originalStream.Position = 0;

        try
        {
            using var image = await Image.LoadAsync(originalStream, cancellationToken);

            image.Mutate(x => x.AutoOrient());

            if (image.Width > thumbnailWidth)
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(thumbnailWidth, 0),
                    Mode = ResizeMode.Max
                }));

            var outStream = new MemoryStream();
            await image.SaveAsWebpAsync(outStream, new WebpEncoder { Quality = thumbnailQuality }, cancellationToken);

            outStream.Position = 0;
            return outStream;
        }
        catch
        {
            return null;
        }
    }
}
