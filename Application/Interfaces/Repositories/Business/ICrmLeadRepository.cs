using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ICrmLeadRepository : IBaseRepository<CrmLead>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<List<ulong>> GetIndustryIdsAsync(ulong leadId, CancellationToken cancellationToken = default);
    Task SyncIndustriesAsync(ulong leadId, IReadOnlyCollection<ulong> industryIds, CancellationToken cancellationToken = default);
    Task<Dictionary<ulong, List<(ulong Id, string Code, string Name)>>> GetIndustriesByLeadIdsAsync(
        IReadOnlyCollection<ulong> leadIds, CancellationToken cancellationToken = default);
}
