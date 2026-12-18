using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IResourceRoleRepository : IBaseRepository<ResourceRole>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> AnyIncludingDeletedAsync(CancellationToken cancellationToken = default);
    Task<ResourceRole?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken = default);
    Task<Dictionary<ulong, int>> GetActiveProjectCountsAsync(CancellationToken cancellationToken = default);
    Task<bool> HasAssignedActiveProjectsAsync(ulong roleId, CancellationToken cancellationToken = default);
    Task<List<ulong>> GetAffectedProjectIdsForDefaultCostChangeAsync(ulong roleId, CancellationToken cancellationToken = default);
    Task<List<ResourceRole>> GetByCodesAsync(IEnumerable<string> codes, CancellationToken cancellationToken = default);
}
