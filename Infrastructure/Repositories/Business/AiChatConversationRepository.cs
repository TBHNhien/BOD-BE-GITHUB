using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AiChatConversationRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AiChatConversation>(dbContextResolver), IAiChatConversationRepository
{
    public async Task<AiChatConversationTarget?> ResolveAsync(
        ulong userId, Guid? publicId, CancellationToken cancellationToken)
    {
        if (publicId is not { } id)
        {
            return await Owned(userId)
                       .OrderByDescending(c => c.LastMessageAt).ThenByDescending(c => c.Id)
                       .Select(c => new AiChatConversationTarget(c.Id, c.PublicId, c.ExternalThreadId, c.InstructionsHash))
                       .FirstOrDefaultAsync(cancellationToken)
                   ?? new AiChatConversationTarget(null, Guid.NewGuid());
        }

        var conversation = await GetDbContext().AiChatConversations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.PublicId == id, cancellationToken);
        if (conversation is null)
            return new AiChatConversationTarget(null, id);

        return conversation.UserId == userId && conversation.DeletedAt is null
            ? new AiChatConversationTarget(
                conversation.Id, id, conversation.ExternalThreadId, conversation.InstructionsHash)
            : null;
    }

    public async Task<ulong> EnsureAsync(
        ulong userId, Guid publicId, string title, DateTime createdAt, CancellationToken cancellationToken)
    {
        // Two requests may store the same new conversation at the same moment; the first insert wins.
        await GetDbContext().Database.ExecuteSqlAsync(
            $"""
             INSERT INTO ai_chat_conversations (user_id, public_id, title, created_at, last_message_at)
             VALUES ({(long)userId}, {publicId}, {title}, {createdAt}, {createdAt})
             ON CONFLICT (public_id) DO NOTHING
             """,
            cancellationToken);

        return await GetDbContext().AiChatConversations.AsNoTracking()
            .Where(c => c.PublicId == publicId && c.UserId == userId)
            .Select(c => c.Id)
            .SingleAsync(cancellationToken);
    }

    public Task SetExternalThreadAsync(ulong id, string externalThreadId, CancellationToken cancellationToken) =>
        GetDbContext().AiChatConversations
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(c => c.ExternalThreadId, externalThreadId)
                .SetProperty(c => c.InstructionsHash, (string?)null), cancellationToken);

    public Task RecordActivityAsync(
        ulong id, DateTime lastMessageAt, string? instructionsHash, CancellationToken cancellationToken) =>
        GetDbContext().AiChatConversations
            .Where(c => c.Id == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(c => c.LastMessageAt, lastMessageAt)
                .SetProperty(c => c.InstructionsHash, instructionsHash), cancellationToken);

    public Task<List<AiChatConversation>> GetPageAsync(
        ulong userId, int skip, int take, CancellationToken cancellationToken) =>
        Owned(userId)
            .Where(c => c.Exchanges.Any())
            .OrderByDescending(c => c.LastMessageAt).ThenByDescending(c => c.Id)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);

    public async Task<bool> RenameAsync(
        ulong userId, Guid publicId, string title, CancellationToken cancellationToken) =>
        await Owned(userId)
            .Where(c => c.PublicId == publicId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Title, title), cancellationToken) > 0;

    public async Task<bool> SoftDeleteAsync(
        ulong userId, Guid publicId, DateTime deletedAt, CancellationToken cancellationToken) =>
        await Owned(userId)
            .Where(c => c.PublicId == publicId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.DeletedAt, (DateTime?)deletedAt), cancellationToken) > 0;

    private IQueryable<AiChatConversation> Owned(ulong userId) =>
        GetDbContext().AiChatConversations.AsNoTracking()
            .Where(c => c.UserId == userId && c.DeletedAt == null);
}
