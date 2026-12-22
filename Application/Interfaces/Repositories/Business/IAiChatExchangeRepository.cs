using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IAiChatExchangeRepository : IBaseRepository<AiChatExchange>
{
    /// <summary>Newest first. Without a conversation id, every conversation the user has not deleted.</summary>
    Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, Guid? conversationId, ulong? beforeId, int limit, CancellationToken cancellationToken);

    Task<AiChatExchangeImage?> GetImageForUserAsync(
        ulong userId, ulong exchangeId, ulong imageId, CancellationToken cancellationToken);

    /// <summary>The conversation's last turns, oldest first.</summary>
    Task<List<AiChatHistoryTurn>> GetLatestTurnsAsync(
        ulong conversationId, int limit, CancellationToken cancellationToken);

    /// <summary>Adds to the conversation's last exchange: the reply after an approval or a form continues that turn.</summary>
    Task ContinueLastExchangeAsync(
        ulong conversationId, string? text, IReadOnlyList<AiChatStep> steps, CancellationToken cancellationToken);

    /// <summary>Keeps what the user answered on saved cards (form, approval, selection), by tool call id.</summary>
    Task RecordCardAnswersAsync(
        ulong conversationId, IReadOnlyDictionary<string, string> answers, CancellationToken cancellationToken);

    Task RecordGeneratedFilesAsync(
        ulong userId,
        IReadOnlyCollection<(string AttachmentId, string? FileName)> files,
        DateTime createdAt,
        CancellationToken cancellationToken);

    Task<bool> CanUserAccessGeneratedFileAsync(
        ulong userId, string attachmentId, CancellationToken cancellationToken);
}
