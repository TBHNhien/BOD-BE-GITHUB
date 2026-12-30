namespace Application.Interfaces.Services;

public interface IProductDocumentStorageService
{
    Task<string?> CopyFromCompanyDocumentAsync(
        string companyDocumentStorageKey,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken = default);

    Task<string?> CreateReadDownloadSasUrlAsync(
        string productStorageKey,
        string fileName,
        string? contentType,
        bool asAttachment = true,
        CancellationToken cancellationToken = default);

    Task DeleteBlobAsync(string productStorageKey, CancellationToken cancellationToken = default);
}
