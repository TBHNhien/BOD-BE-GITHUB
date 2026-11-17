using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IVietnamProvinceRepository : IBaseRepository<VietnamProvince>
{
    Task<int> RebuildNameSearchNormalizedAsync(CancellationToken cancellationToken = default);
}
