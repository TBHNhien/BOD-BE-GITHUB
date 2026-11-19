using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IPartnerRepository : IBaseRepository<Partner>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
}
