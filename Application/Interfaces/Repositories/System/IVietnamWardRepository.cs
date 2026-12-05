using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IVietnamWardRepository : IBaseRepository<VietnamWard>
{
    Task<int> RebuildNameSearchNormalizedAsync(CancellationToken cancellationToken = default);
}
