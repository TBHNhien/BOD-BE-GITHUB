using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AiChatExchangeRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AiChatExchange>(dbContextResolver), IAiChatExchangeRepository
{
    /// <summary>A card can be answered a few questions after it was shown.</summary>
    private const int AnsweredCardLookback = 20;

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

    public async Task ContinueLastExchangeAsync(
        ulong conversationId, string? text, IReadOnlyList<AiChatStep> steps, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var last = await db.AiChatExchanges
            .Where(exchange => exchange.ConversationId == conversationId)
            .OrderByDescending(exchange => exchange.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (last is null)
            return;

        if (steps.Count > 0)
        {
            // An exchange saved without steps keeps its text as the first one.
            var saved = AiChatSteps.FromJson(last.StepsJson)
                ?? (last.Answer.Length > 0 ? [new AiChatStep(Text: last.Answer)] : []);
            last.StepsJson = AiChatSteps.ToJson([.. saved, .. steps]);
        }

        if (!string.IsNullOrWhiteSpace(text))
            last.Answer = last.Answer.Length == 0 ? text : $"{last.Answer}\n\n{text}";

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordCardAnswersAsync(
        ulong conversationId, IReadOnlyDictionary<string, string> answers, CancellationToken cancellationToken)
    {
        if (answers.Count == 0)
            return;

        var db = GetDbContext();
        var recent = await db.AiChatExchanges
            .Where(exchange => exchange.ConversationId == conversationId && exchange.StepsJson != null)
            .OrderByDescending(exchange => exchange.Id)
            .Take(AnsweredCardLookback)
            .ToListAsync(cancellationToken);

        foreach (var exchange in recent)
        {
            var steps = AiChatSteps.FromJson(exchange.StepsJson);
            if (steps is null || !steps.Any(IsAnswered))
                continue;

            exchange.StepsJson = AiChatSteps.ToJson(
                steps.ConvertAll(step => IsAnswered(step) ? step with { Result = answers[step.ToolCallId!] } : step));
        }

        await db.SaveChangesAsync(cancellationToken);

        bool IsAnswered(AiChatStep step) =>
            step is { ToolCallId: { } id, Result: null } && answers.ContainsKey(id);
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
