using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

/// <summary>The conversation a message goes to. <see cref="Id"/> is null until it is first stored.</summary>
public sealed record AiChatConversationTarget(
    ulong? Id,
    Guid PublicId,
    string? ExternalThreadId = null,
    string? InstructionsHash = null);

public interface IAiChatConversationRepository : IBaseRepository<AiChatConversation>
{
    /// <summary>
    /// The user's conversation with this id, or a new one when nobody uses the id yet. Without an id, the user's latest
    /// conversation. Null when the id belongs to someone else or to a deleted conversation.
    /// </summary>
    Task<AiChatConversationTarget?> ResolveAsync(ulong userId, Guid? publicId, CancellationToken cancellationToken);

    /// <summary>Stores the conversation if it is new and returns its id.</summary>
    Task<ulong> EnsureAsync(
        ulong userId, Guid publicId, string title, DateTime createdAt, CancellationToken cancellationToken);

    /// <summary>Links another AI thread, which holds no instructions yet.</summary>
    Task SetExternalThreadAsync(ulong id, string externalThreadId, CancellationToken cancellationToken);

    Task RecordActivityAsync(
        ulong id, DateTime lastMessageAt, string? instructionsHash, CancellationToken cancellationToken);

    /// <summary>The user's conversations that have at least one saved exchange, most recent first.</summary>
    Task<List<AiChatConversation>> GetPageAsync(
        ulong userId, int skip, int take, CancellationToken cancellationToken);

    Task<bool> RenameAsync(ulong userId, Guid publicId, string title, CancellationToken cancellationToken);

    Task<bool> SoftDeleteAsync(
        ulong userId, Guid publicId, DateTime deletedAt, CancellationToken cancellationToken);
}
