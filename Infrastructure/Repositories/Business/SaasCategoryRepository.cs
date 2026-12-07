using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class SaasCategoryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SaasCategory>(dbContextResolver), ISaasCategoryRepository
{
    public override void Remove(SaasCategory entity)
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

    public Task<SaasCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().SaasCategories
            .FromSql($"SELECT * FROM saas_categories WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SaasCategory?> GetByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().SaasCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}
