using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AiChatExchangeRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AiChatExchange>(dbContextResolver), IAiChatExchangeRepository
{
    public Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, Guid? conversationId, ulong? beforeId, int limit, CancellationToken cancellationToken)
    {
        var query = GetDbContext().AiChatExchanges.AsNoTracking()
            .Include(exchange => exchange.Conversation)
            .Include(exchange => exchange.Images.OrderBy(image => image.SortOrder))
            .Where(exchange => exchange.UserId == userId && exchange.Conversation.DeletedAt == null);

        if (conversationId is { } publicId)
            query = query.Where(exchange => exchange.Conversation.PublicId == publicId);

        if (beforeId is { } id)
            query = query.Where(exchange => exchange.Id < id);

        return query.OrderByDescending(exchange => exchange.Id).Take(limit).ToListAsync(cancellationToken);
    }

    public Task<AiChatExchangeImage?> GetImageForUserAsync(
        ulong userId, ulong exchangeId, ulong imageId, CancellationToken cancellationToken) =>
        GetDbContext().AiChatExchangeImages.AsNoTracking()
            .FirstOrDefaultAsync(
                image => image.Id == imageId
                    && image.ExchangeId == exchangeId
                    && image.Exchange.UserId == userId
                    && image.Exchange.Conversation.DeletedAt == null,
                cancellationToken);

    public async Task<List<AiChatHistoryTurn>> GetLatestTurnsAsync(
        ulong conversationId, int limit, CancellationToken cancellationToken)
    {
        var turns = await GetDbContext().AiChatExchanges.AsNoTracking()
            .Where(exchange => exchange.ConversationId == conversationId)
            .OrderByDescending(exchange => exchange.Id)
            .Take(limit)
            .Select(exchange => new AiChatHistoryTurn(exchange.Question, exchange.Answer, exchange.Images.Count))
            .ToListAsync(cancellationToken);
        turns.Reverse();
        return turns;
    }

    public async Task AppendToLastAnswerAsync(
        ulong conversationId, string text, CancellationToken cancellationToken)
    {
        var exchanges = GetDbContext().AiChatExchanges;
        var lastId = await exchanges
            .Where(exchange => exchange.ConversationId == conversationId)
            .MaxAsync(exchange => (ulong?)exchange.Id, cancellationToken);
        if (lastId is null)
            return;

        await exchanges
            .Where(exchange => exchange.Id == lastId)
            .ExecuteUpdateAsync(set => set.SetProperty(
                exchange => exchange.Answer,
                exchange => exchange.Answer == "" ? text : exchange.Answer + "\n\n" + text), cancellationToken);
    }

    public async Task RecordGeneratedFilesAsync(
        ulong userId,
        IReadOnlyCollection<(string AttachmentId, string? FileName)> files,
        DateTime createdAt,
        CancellationToken cancellationToken)
    {
        if (files.Count == 0)
            return;

        var db = GetDbContext();
        var ids = files.Select(f => f.AttachmentId).Distinct(StringComparer.Ordinal).ToList();
        var existing = await db.AiChatGeneratedFiles.AsNoTracking()
            .Where(f => ids.Contains(f.AttachmentId))
            .Select(f => f.AttachmentId)
            .ToListAsync(cancellationToken);

        var existingSet = existing.ToHashSet(StringComparer.Ordinal);
        var added = false;
        foreach (var (attachmentId, fileName) in files.DistinctBy(f => f.AttachmentId, StringComparer.Ordinal))
        {
            if (existingSet.Contains(attachmentId))
                continue;

            db.AiChatGeneratedFiles.Add(new AiChatGeneratedFile
            {
                UserId = userId,
                AttachmentId = attachmentId,
                FileName = string.IsNullOrWhiteSpace(fileName)
                    ? null
                    : (fileName.Length <= 255 ? fileName : fileName[..255]),
                CreatedAt = createdAt
            });
            added = true;
        }

        if (added)
            await db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> CanUserAccessGeneratedFileAsync(
        ulong userId, string attachmentId, CancellationToken cancellationToken) =>
        GetDbContext().AiChatGeneratedFiles.AsNoTracking()
            .AnyAsync(f => f.AttachmentId == attachmentId && f.UserId == userId, cancellationToken);
}
