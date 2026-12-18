using Domain.Entities.Business;
using Application.Handlers.Partners.DTOs;

namespace Application.Interfaces.Repositories.Business;

public interface IPartnerRepository : IBaseRepository<Partner>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<List<PartnerProductResponse>> GetPartnerProductsAsync(ulong partnerId, CancellationToken cancellationToken);
    Task PopulateRelationshipSummariesAsync(IList<PartnerListItemResponse> partners, CancellationToken cancellationToken);
    Task<List<ulong>> GetIndustryIdsAsync(ulong partnerId, CancellationToken cancellationToken = default);
    Task SyncIndustriesAsync(ulong partnerId, IReadOnlyCollection<ulong> industryIds, CancellationToken cancellationToken = default);
    Task<Dictionary<ulong, List<(ulong Id, string Code, string Name)>>> GetIndustriesByPartnerIdsAsync(
        IReadOnlyCollection<ulong> partnerIds, CancellationToken cancellationToken = default);
}
