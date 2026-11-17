using Domain.Entities.System;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IFileService
{
    public string GetFileUrl(FileAttachment? file, bool preferThumbnail = true);
    public Task<Stream> GetFileStreamAsync(FileAttachment? file, CancellationToken cancellationToken = default);
    public Task<string> GetFileBase64Async(FileAttachment? file, CancellationToken cancellationToken = default);

    public Task<FileAttachment> UploadFileAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        StorageTypeEnum storageType,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    );

    public Task DeleteFileAsync(FileAttachment? file, CancellationToken cancellationToken = default);

    public Task GenerateThumbnailAsync(
        List<FileAttachment> files,
        int thumbnailWidth = 480,
        int thumbnailQuality = 75,
        CancellationToken cancellationToken = default
    );
}