using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class CrmOpportunityStageHistoryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CrmOpportunityStageHistory>(dbContextResolver), ICrmOpportunityStageHistoryRepository
{
}
