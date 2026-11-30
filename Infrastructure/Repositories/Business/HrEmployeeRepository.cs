using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class HrEmployeeRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<HrEmployee>(dbContextResolver), IHrEmployeeRepository
{
}
