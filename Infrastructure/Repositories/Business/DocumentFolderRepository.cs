using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class DocumentFolderRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<DocumentFolder>(dbContextResolver), IDocumentFolderRepository
{
    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();
        return await dbContext.DocumentFolders
            .AsNoTracking()
            .AnyAsync(x => x.Code == code, cancellationToken);
    }

    public async Task<List<DocumentFolder>> GetAllOrderedAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.DocumentFolders
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<DocumentFolder>> GetTrackedSharePointFoldersAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.DocumentFolders
            .Where(x => x.Source == DocumentSource.SHAREPOINT && x.ExternalId != null)
            .ToListAsync(cancellationToken);
    }

    public void Detach(DocumentFolder entity)
    {
        var dbContext = GetDbContext();
        dbContext.Entry(entity).State = EntityState.Detached;
    }

    public Task<bool> HasChildFoldersAsync(ulong folderId, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.DocumentFolders
            .AsNoTracking()
            .AnyAsync(x => x.ParentId == folderId, cancellationToken);
    }

    public Task<bool> HasDocumentsAsync(ulong folderId, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.CompanyDocuments
            .AsNoTracking()
            .AnyAsync(x => x.FolderId == folderId, cancellationToken);
    }
}
