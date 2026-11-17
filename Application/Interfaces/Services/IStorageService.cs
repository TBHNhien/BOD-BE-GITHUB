using Domain.Enums;

namespace Application.Interfaces.Services;

public interface IStorageService
{
    public StorageTypeEnum StorageType { get; }

    public string GetFileUrl(string filePath);
    public Task<Stream> GetFileStreamAsync(string filePath, CancellationToken cancellationToken = default);
    public Task<string> GetFileBase64Async(string filePath, CancellationToken cancellationToken = default);

    public Task<string> UploadFileAsync(
        Stream fileStream, string fileName, string contentType,
        CancellationToken cancellationToken = default
    );

    public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default);
}