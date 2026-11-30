using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class HrSyncLogRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<HrSyncLog>(dbContextResolver), IHrSyncLogRepository
{
}
