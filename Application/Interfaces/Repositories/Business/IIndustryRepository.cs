using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IIndustryRepository : IBaseRepository<Industry>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Industry?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
}
