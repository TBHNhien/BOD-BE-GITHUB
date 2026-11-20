using Domain.Entities.Business;
using Application.Handlers.Partners.DTOs;

namespace Application.Interfaces.Repositories.Business;

public interface IPartnerRepository : IBaseRepository<Partner>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<List<PartnerProductResponse>> GetPartnerProductsAsync(ulong partnerId, CancellationToken cancellationToken);
    Task PopulateRelationshipSummariesAsync(IList<PartnerListItemResponse> partners, CancellationToken cancellationToken);
}
