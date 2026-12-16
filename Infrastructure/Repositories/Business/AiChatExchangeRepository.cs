using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AiChatExchangeRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AiChatExchange>(dbContextResolver), IAiChatExchangeRepository
{
    public Task<List<AiChatExchange>> GetHistoryAsync(
        ulong userId, ulong? beforeId, int limit, CancellationToken cancellationToken)
    {
        var query = GetDbContext().AiChatExchanges.AsNoTracking()
            .Include(exchange => exchange.Images.OrderBy(image => image.SortOrder))
            .Where(exchange => exchange.UserId == userId);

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
                    && image.Exchange.UserId == userId,
                cancellationToken);

    public Task<string?> GetLatestExternalThreadIdAsync(
        ulong userId, CancellationToken cancellationToken) =>
        GetDbContext().AiChatExchanges.AsNoTracking()
            .Where(exchange => exchange.UserId == userId && exchange.ExternalThreadId != null)
            .OrderByDescending(exchange => exchange.Id)
            .Select(exchange => exchange.ExternalThreadId)
            .FirstOrDefaultAsync(cancellationToken);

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
