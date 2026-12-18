using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ISharePointSyncSettingRepository : IBaseRepository<SharePointSyncSetting>
{
    Task<SharePointSyncSetting?> GetActiveAsync(bool asNoTracking = true, CancellationToken cancellationToken = default);
    Task<int> DeleteAllAsync(CancellationToken cancellationToken = default);
}
