using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ISaasCategoryRepository : IBaseRepository<SaasCategory>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<SaasCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<SaasCategory?> GetByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken);
}
