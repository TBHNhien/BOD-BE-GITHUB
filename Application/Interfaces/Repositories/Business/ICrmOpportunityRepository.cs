using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface ICrmOpportunityRepository : IBaseRepository<CrmOpportunity>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
}
