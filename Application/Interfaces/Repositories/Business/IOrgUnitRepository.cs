using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IOrgUnitRepository : IBaseRepository<OrgUnit>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> AnyIncludingDeletedAsync(CancellationToken cancellationToken = default);
}
