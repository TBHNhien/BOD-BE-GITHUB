using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IAiChatExchangeRepository : IBaseRepository<AiChatExchange>
{
    Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, ulong? beforeId, int limit, CancellationToken cancellationToken);

    Task<AiChatExchangeImage?> GetImageForUserAsync(
        ulong userId, ulong exchangeId, ulong imageId, CancellationToken cancellationToken);

    Task<string?> GetLatestExternalThreadIdAsync(
        ulong userId, CancellationToken cancellationToken);

    Task RecordGeneratedFilesAsync(
        ulong userId,
        IReadOnlyCollection<(string AttachmentId, string? FileName)> files,
        DateTime createdAt,
        CancellationToken cancellationToken);

    Task<bool> CanUserAccessGeneratedFileAsync(
        ulong userId, string attachmentId, CancellationToken cancellationToken);
}
