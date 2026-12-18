using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class SharePointSyncSettingRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<SharePointSyncSetting>(dbContextResolver), ISharePointSyncSettingRepository
{
    public Task<SharePointSyncSetting?> GetActiveAsync(
        bool asNoTracking = true,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        IQueryable<SharePointSyncSetting> query = dbContext.SharePointSyncSettings;
        if (asNoTracking)
            query = query.AsNoTracking();

        return query
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return dbContext.SharePointSyncSettings.ExecuteDeleteAsync(cancellationToken);
    }
}
