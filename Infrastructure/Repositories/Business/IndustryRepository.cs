using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class IndustryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Industry>(dbContextResolver), IIndustryRepository
{
    public override void Remove(Industry entity)
    {
        var tracker = GetDbContext().ChangeTracker;
        var originalTiming = tracker.CascadeDeleteTiming;
        // Let the audit interceptor turn DELETE into UPDATE before EF processes
        // required Restrict relationships, including links already tracked in this scope.
        tracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        try
        {
            base.Remove(entity);
        }
        finally
        {
            tracker.CascadeDeleteTiming = originalTiming;
        }
    }

    public async Task<bool> CodeExistsAsync(
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            industry => industry.Code == code && (!excludingId.HasValue || industry.Id != excludingId.Value),
            cancellationToken);
    }

    public Task<Industry?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().Industries
            // Serialize changes to the same industry row.
            .FromSql($"SELECT * FROM industries WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
