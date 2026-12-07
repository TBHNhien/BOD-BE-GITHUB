using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class AccountingDocumentCategoryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AccountingDocumentCategory>(dbContextResolver), IAccountingDocumentCategoryRepository
{
    public override void Remove(AccountingDocumentCategory entity)
    {
        var tracker = GetDbContext().ChangeTracker;
        var originalTiming = tracker.CascadeDeleteTiming;
        tracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        try { base.Remove(entity); }
        finally { tracker.CascadeDeleteTiming = originalTiming; }
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public Task<AccountingDocumentCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken = default) =>
        GetDbContext().AccountingDocumentCategories
            .FromSql($"SELECT * FROM accounting_document_categories WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<AccountingDocumentCategory>> GetAllIncludingDeletedAsync(CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetAllAsync(
            orderBy: q => q.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ThenBy(x => x.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);
    }
}
