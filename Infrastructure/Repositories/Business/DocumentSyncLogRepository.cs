using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class DocumentSyncLogRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<DocumentSyncLog>(dbContextResolver), IDocumentSyncLogRepository
{
    public Task<bool> HasRunningSyncAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.DocumentSyncLogs
            .AsNoTracking()
            .AnyAsync(x => x.Status == DocumentSyncStatus.RUNNING, cancellationToken);
    }

    public Task<int> MarkStaleRunningSyncsAsFailedAsync(
        DateTime staleBeforeUtc,
        DateTime completedAtUtc,
        string errorMessage,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.DocumentSyncLogs
            .Where(x => x.Status == DocumentSyncStatus.RUNNING && x.StartedAt < staleBeforeUtc)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, DocumentSyncStatus.FAILED)
                .SetProperty(x => x.CompletedAt, completedAtUtc)
                .SetProperty(x => x.ErrorMessage, errorMessage),
                cancellationToken);
    }

    public Task MarkAsFailedAsync(
        ulong syncLogId,
        DateTime completedAtUtc,
        string? errorMessage,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.DocumentSyncLogs
            .Where(x => x.Id == syncLogId && x.Status == DocumentSyncStatus.RUNNING)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, DocumentSyncStatus.FAILED)
                .SetProperty(x => x.CompletedAt, completedAtUtc)
                .SetProperty(x => x.ErrorMessage, errorMessage),
                cancellationToken);
    }

    public Task<int> MarkAllRunningSyncsAsFailedAsync(
        DateTime completedAtUtc,
        string errorMessage,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.DocumentSyncLogs
            .Where(x => x.Status == DocumentSyncStatus.RUNNING)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, DocumentSyncStatus.FAILED)
                .SetProperty(x => x.CompletedAt, completedAtUtc)
                .SetProperty(x => x.ErrorMessage, errorMessage),
                cancellationToken);
    }

    public async Task<IPaginate<DocumentSyncLog>> GetPagedLogsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        var query = dbContext.DocumentSyncLogs
            .AsNoTracking()
            .OrderByDescending(x => x.StartedAt)
            .ThenByDescending(x => x.Id);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new Paginate<DocumentSyncLog>
        {
            Page = page,
            Size = pageSize,
            Total = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            Items = items
        };
    }
}
