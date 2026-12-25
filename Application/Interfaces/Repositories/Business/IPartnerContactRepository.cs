using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IPartnerContactRepository : IBaseRepository<PartnerContact>
{
    Task<List<PartnerContact>> GetByPartnerIdAsync(ulong partnerId, CancellationToken cancellationToken = default);
}
